using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Models;
using OpenDeepWiki.Services.Auth;
using OpenDeepWiki.Services.GitHub;
using OpenDeepWiki.Services.Organizations;

namespace OpenDeepWiki.Services.Repositories;

[MiniApi(Route = "/api/v1/repositories")]
[Tags("Repositories")]
public class RepositoryService(
    IContext context,
    IGitPlatformService gitPlatformService,
    IUserContext userContext,
    IGitHubAppService gitHubAppService,
    IOrganizationService organizationService,
    IOptions<RepositoryAnalyzerOptions> repositoryOptions)
{
    [HttpPost("/submit")]
    public async Task<Repository> SubmitAsync([FromBody] RepositorySubmitRequest request)
    {
        var currentUserId = GetCurrentUserId();

        if (!request.IsPublic && string.IsNullOrWhiteSpace(request.AuthAccount) && string.IsNullOrWhiteSpace(request.AuthPassword))
        {
            throw new InvalidOperationException("Credentials are required when setting a repository to private");
        }

        // Normalize Git URL (convert SSH to HTTPS, clean up tree/blob paths)
        var normalizedUrl = RepositorySource.Parse(request.GitUrl).Location;
        if (string.IsNullOrWhiteSpace(normalizedUrl))
        {
            normalizedUrl = request.GitUrl;
        }

        // Verify if the same repository already exists (same GitUrl + BranchName)
        var repoQuery = context.Repositories
            .AsNoTracking()
            .Where(r => r.GitUrl == normalizedUrl && !r.IsDeleted);

        var existing = await repoQuery
            .Join(context.RepositoryBranches, r => r.Id, b => b.RepositoryId, (r, b) => new { Repo = r, Branch = b })
            .Where(x => x.Branch.BranchName == request.BranchName)
            .Select(x => new { Repo = x.Repo, Status = x.Repo.Status })
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            if (existing.Status == RepositoryStatus.Completed)
            {
                throw new InvalidOperationException("A repository with the same branch already exists for this Git URL. Please do not submit duplicates.");
            }

            // Allow re-submission: return existing repository if not completed
            return existing.Repo;
        }

        // Get star and fork counts for public repositories
        int starCount = 0;
        int forkCount = 0;
        
        if (string.IsNullOrWhiteSpace(request.AuthPassword) && IsPublicPlatform(request.GitUrl))
        {
            var stats = await gitPlatformService.GetRepoStatsAsync(request.GitUrl);
            if (stats != null)
            {
                starCount = stats.StarCount;
                forkCount = stats.ForkCount;
            }
        }

        // Server-side visibility verification: check actual repo visibility
        var effectiveIsPublic = request.IsPublic;
        if (IsPublicPlatform(request.GitUrl) && !string.IsNullOrWhiteSpace(request.GitUrl))
        {
            var repoInfo = await gitPlatformService.CheckRepoExistsByUrlAsync(request.GitUrl);
            if (repoInfo.Exists)
            {
                effectiveIsPublic = !repoInfo.IsPrivate;
            }
        }

        return await CreateRepositoryAsync(
            currentUserId,
            request.GitUrl,
            request.RepoName,
            request.OrgName,
            request.BranchName,
            request.LanguageCode,
            effectiveIsPublic,
            request.AuthAccount,
            request.AuthPassword,
            starCount,
            forkCount);
    }

    [HttpPost("/submit-archive")]
    public async Task<Repository> SubmitArchiveAsync([FromForm] ArchiveRepositorySubmitRequest request)
    {
        var currentUserId = GetCurrentUserId();

        if (request.Archive == null || request.Archive.Length <= 0)
        {
            throw new InvalidOperationException("Please upload a ZIP archive");
        }

        if (!request.Archive.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only ZIP archives are supported for import");
        }

        var branchName = NormalizeBranchName(request.BranchName);
        var uploadsDirectory = GetArchiveUploadsDirectory(currentUserId);
        Directory.CreateDirectory(uploadsDirectory);

        var uploadedArchivePath = Path.Combine(
            uploadsDirectory,
            $"{Guid.NewGuid():N}{Path.GetExtension(request.Archive.FileName)}");

        await using (var stream = new FileStream(uploadedArchivePath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await request.Archive.CopyToAsync(stream);
        }

        return await CreateRepositoryAsync(
            currentUserId,
            RepositorySource.EncodeArchivePath(uploadedArchivePath),
            request.RepoName,
            request.OrgName,
            branchName,
            request.LanguageCode,
            request.IsPublic,
            null,
            null,
            0,
            0);
    }

    [HttpPost("/submit-local")]
    public async Task<Repository> SubmitLocalDirectoryAsync([FromBody] LocalDirectoryRepositorySubmitRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var normalizedPath = NormalizeLocalDirectoryPath(request.LocalPath);

        if (!Directory.Exists(normalizedPath))
        {
            throw new DirectoryNotFoundException("Local directory does not exist");
        }

        EnsureLocalPathAllowed(normalizedPath);

        return await CreateRepositoryAsync(
            currentUserId,
            RepositorySource.EncodeLocalDirectoryPath(normalizedPath),
            request.RepoName,
            request.OrgName,
            NormalizeBranchName(request.BranchName),
            request.LanguageCode,
            request.IsPublic,
            null,
            null,
            0,
            0);
    }

    [HttpPost("/assign")]
    public async Task<RepositoryAssignment> AssignAsync([FromBody] RepositoryAssignRequest request)
    {
        var repository = await context.Repositories
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.RepositoryId);

        if (repository is null)
        {
            throw new InvalidOperationException("Repository not found");
        }

        var assignment = new RepositoryAssignment
        {
            Id = Guid.NewGuid().ToString(),
            RepositoryId = request.RepositoryId,
            DepartmentId = request.DepartmentId,
            AssigneeUserId = request.AssigneeUserId
        };

        context.RepositoryAssignments.Add(assignment);
        await context.SaveChangesAsync();
        return assignment;
    }

    /// <summary>
    /// Get repository list (with status)
    /// </summary>
    [HttpGet("/list")]
    public async Task<RepositoryListResponse> GetListAsync(
        [FromQuery] bool? isPublic = null,
        [FromQuery] string? keyword = null,
        [FromQuery] string? language = null,
        [FromQuery] string? ownerId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortOrder = null,
        [FromQuery] RepositoryStatus? status = null)
    {
        var query = context.Repositories.AsNoTracking().Where(r => !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(ownerId))
        {
            query = query.Where(r => r.OwnerUserId == ownerId && !r.IsDepartmentOwned);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (isPublic.HasValue)
        {
            query = query.Where(r => r.IsPublic == isPublic.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowerKeyword = keyword.ToLower();
            query = query.Where(r => 
                r.OrgName.ToLower().Contains(lowerKeyword) || 
                r.RepoName.ToLower().Contains(lowerKeyword));
        }

        if (!string.IsNullOrWhiteSpace(language))
        {
            query = query.Where(r => r.PrimaryLanguage == language);
        }

        var total = await query.CountAsync();

        // Sorting
        IOrderedQueryable<Repository> orderedQuery;
        var isDesc = string.IsNullOrWhiteSpace(sortOrder) || sortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase);
        
        if (sortBy?.Equals("updatedAt", StringComparison.OrdinalIgnoreCase) == true)
        {
            orderedQuery = isDesc ? query.OrderByDescending(r => r.UpdatedAt) : query.OrderBy(r => r.UpdatedAt);
        }
        else if (sortBy?.Equals("status", StringComparison.OrdinalIgnoreCase) == true)
        {
            // Status sorting priority: Processing(1) > Pending(0) > Completed(2) > Failed(3)
            // Use custom sorting weights
            orderedQuery = query.OrderBy(r => 
                r.Status == RepositoryStatus.Processing ? 0 :
                r.Status == RepositoryStatus.Pending ? 1 :
                r.Status == RepositoryStatus.Completed ? 2 : 3)
                .ThenByDescending(r => r.CreatedAt);
        }
        else
        {
            orderedQuery = isDesc ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt);
        }

        var repositories = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new RepositoryListResponse
        {
            Total = total,
            Items = repositories.Select(r => new RepositoryItemResponse
            {
                Id = r.Id,
                OrgName = r.OrgName,
                RepoName = r.RepoName,
                GitUrl = r.SourceLocation,
                SourceType = r.SourceType,
                SourceLocation = r.SourceLocation,
                Status = r.Status,
                IsPublic = r.IsPublic,
                HasPassword = !string.IsNullOrWhiteSpace(r.AuthPassword),
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                StarCount = r.StarCount,
                ForkCount = r.ForkCount,
                PrimaryLanguage = r.PrimaryLanguage
            }).ToList()
        };
    }

    /// <summary>
    /// Update repository visibility
    /// </summary>
    [HttpPost("/visibility")]
    public async Task<IResult> UpdateVisibilityAsync([FromBody] UpdateVisibilityRequest request)
    {
        try
        {
            var currentUserId = userContext.UserId;
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Results.Json(new UpdateVisibilityResponse
                {
                    Id = request.RepositoryId,
                    IsPublic = request.IsPublic,
                    Success = false,
                    ErrorMessage = "User not logged in"
                }, statusCode: StatusCodes.Status401Unauthorized);
            }

            // Find repository
            var repository = await context.Repositories
                .FirstOrDefaultAsync(item => item.Id == request.RepositoryId);

            // Repository not found
            if (repository is null)
            {
                return Results.NotFound(new UpdateVisibilityResponse
                {
                    Id = request.RepositoryId,
                    IsPublic = request.IsPublic,
                    Success = false,
                    ErrorMessage = "Repository not found"
                });
            }

            // Verify ownership
            if (repository.OwnerUserId != currentUserId)
            {
                // Allow admin to manage department-owned repos in their departments
                var allowed = false;
                if (repository.IsDepartmentOwned)
                {
                    var isAdmin = userContext.User?.IsInRole("Admin") == true;
                    if (isAdmin)
                    {
                        var deptRepos = await organizationService.GetDepartmentRepositoriesAsync(currentUserId);
                        if (deptRepos.Any(r => r.RepositoryId == repository.Id))
                        {
                            allowed = true;
                        }
                    }
                }

                if (!allowed)
                {
                    return Results.Json(new UpdateVisibilityResponse
                    {
                        Id = request.RepositoryId,
                        IsPublic = repository.IsPublic,
                        Success = false,
                        ErrorMessage = "You do not have permission to modify this repository"
                    }, statusCode: StatusCodes.Status403Forbidden);
                }
            }

            // Repositories without credentials cannot be set to private
            if (!request.IsPublic && string.IsNullOrWhiteSpace(repository.AuthPassword))
            {
                return Results.BadRequest(new UpdateVisibilityResponse
                {
                    Id = request.RepositoryId,
                    IsPublic = repository.IsPublic,
                    Success = false,
                    ErrorMessage = "Credentials are required when setting a repository to private"
                });
            }

            // Update visibility
            repository.IsPublic = request.IsPublic;
            await context.SaveChangesAsync();

            return Results.Ok(new UpdateVisibilityResponse
            {
                Id = repository.Id,
                IsPublic = repository.IsPublic,
                Success = true,
                ErrorMessage = null
            });
        }
        catch (Exception)
        {
            return Results.Json(new UpdateVisibilityResponse
            {
                Id = request.RepositoryId,
                IsPublic = request.IsPublic,
                Success = false,
                ErrorMessage = "Internal server error"
            }, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Determine if it is a public platform that supports getting statistics
    /// </summary>
    private static bool IsPublicPlatform(string gitUrl)
    {
        if (string.IsNullOrWhiteSpace(gitUrl))
        {
            return false;
        }

        // Normalize SSH URLs before checking
        var normalizedUrl = gitUrl;
        var match = System.Text.RegularExpressions.Regex.Match(
            gitUrl, @"^git@([^:]+):([^/]+/[^/]+?)(\.git)?$");
        if (match.Success)
        {
            var host = match.Groups[1].Value;
            var path = match.Groups[2].Value;
            normalizedUrl = $"https://{host}/{path}";
        }

        if (!RepositorySource.IsGit(normalizedUrl))
        {
            return false;
        }

        try
        {
            var uri = new Uri(normalizedUrl);
            var host = uri.Host.ToLowerInvariant();
            return host is "github.com" or "gitee.com" or "gitlab.com";
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Regenerate repository documents
    /// </summary>
    [HttpPost("/regenerate")]
    public async Task<RegenerateResponse> RegenerateAsync([FromBody] RegenerateRequest request, CancellationToken cancellationToken = default)
    {
        var currentUserId = userContext.UserId;
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return new RegenerateResponse
            {
                Success = false,
                ErrorMessage = "User not logged in"
            };
        }

        var repository = await context.Repositories
            .FirstOrDefaultAsync(item => item.OrgName == request.Owner && item.RepoName == request.Repo);

        if (repository is null)
        {
            return new RegenerateResponse
            {
                Success = false,
                ErrorMessage = "Repository not found"
            };
        }

        // Verify ownership
        if (repository.OwnerUserId != currentUserId)
        {
            // Allow admin to manage department-owned repos in their departments
            var allowed = false;
            if (repository.IsDepartmentOwned)
            {
                var isAdmin = userContext.User?.IsInRole("Admin") == true;
                if (isAdmin)
                {
                    var deptRepos = await organizationService.GetDepartmentRepositoriesAsync(currentUserId);
                    if (deptRepos.Any(r => r.RepositoryId == repository.Id))
                    {
                        allowed = true;
                    }
                }
            }

            if (!allowed)
            {
                return new RegenerateResponse
                {
                    Success = false,
                    ErrorMessage = "You do not have permission to operate on this repository"
                };
            }
        }

        // Only repositories in Failed or Completed status can be regenerated
        if (repository.Status != RepositoryStatus.Failed && repository.Status != RepositoryStatus.Completed)
        {
            return new RegenerateResponse
            {
                Success = false,
                ErrorMessage = "Repository is currently being processed and cannot be regenerated"
            };
        }

        // Get all branch language IDs for the repository
        var branchLanguageIds = await context.RepositoryBranches
            .Where(b => b.RepositoryId == repository.Id)
            .Join(context.BranchLanguages, b => b.Id, l => l.RepositoryBranchId, (b, l) => l.Id)
            .ToListAsync(cancellationToken);

        // Clear previously generated document catalog, document files, and processing logs (parallel query)
        var oldCatalogsTask = context.DocCatalogs
            .Where(c => branchLanguageIds.Contains(c.BranchLanguageId))
            .ToListAsync(cancellationToken);

        var oldLogsTask = context.RepositoryProcessingLogs
            .Where(log => log.RepositoryId == repository.Id)
            .ToListAsync(cancellationToken);

        await Task.WhenAll(oldCatalogsTask, oldLogsTask);

        var oldCatalogs = await oldCatalogsTask;
        var oldLogs = await oldLogsTask;

        // Collect associated document file IDs
        var docFileIds = oldCatalogs
            .Where(c => c.DocFileId != null)
            .Select(c => c.DocFileId!)
            .Distinct()
            .ToList();

        // Clear document catalog
        if (oldCatalogs.Count > 0)
        {
            context.DocCatalogs.RemoveRange(oldCatalogs);
        }

        // Clear document files
        if (docFileIds.Count > 0)
        {
            var oldDocFiles = await context.DocFiles
                .Where(f => docFileIds.Contains(f.Id))
                .ToListAsync(cancellationToken);

            if (oldDocFiles.Count > 0)
            {
                context.DocFiles.RemoveRange(oldDocFiles);
            }
        }

        // Clear previous processing logs
        if (oldLogs.Count > 0)
        {
            context.RepositoryProcessingLogs.RemoveRange(oldLogs);
        }

        // Reset status to Pending, the Worker will automatically pick it up for processing
        repository.Status = RepositoryStatus.Pending;
        await context.SaveChangesAsync();

        return new RegenerateResponse
        {
            Success = true
        };
    }

    /// <summary>
    /// Get repository branch list (from Git platform API)
    /// </summary>
    [HttpGet("/branches")]
    public async Task<GitBranchesResponse> GetBranchesAsync([FromQuery] string gitUrl)
    {
        if (string.IsNullOrWhiteSpace(gitUrl))
        {
            return new GitBranchesResponse
            {
                Branches = [],
                DefaultBranch = null,
                IsSupported = false
            };
        }

        var result = await gitPlatformService.GetBranchesAsync(gitUrl);
        
        return new GitBranchesResponse
        {
            Branches = result.Branches.Select(b => new GitBranchItem
            {
                Name = b.Name,
                IsDefault = b.IsDefault
            }).ToList(),
            DefaultBranch = result.DefaultBranch,
            IsSupported = result.IsSupported
        };
    }

    /// <summary>
    /// Check if the repository exists (supports multiple platforms, accepts full Git URL)
    /// </summary>
    [HttpGet("/check")]
    public async Task<GitRepoCheckResponse> CheckByUrlAsync([FromQuery] string gitUrl)
    {
        if (string.IsNullOrWhiteSpace(gitUrl))
        {
            return new GitRepoCheckResponse
            {
                Exists = false,
                Name = null,
                Description = null,
                DefaultBranch = null,
                StarCount = 0,
                ForkCount = 0,
                Language = null,
                AvatarUrl = null,
                IsPrivate = false,
                GitUrl = null
            };
        }

        var repoInfo = await gitPlatformService.CheckRepoExistsByUrlAsync(gitUrl);

        return new GitRepoCheckResponse
        {
            Exists = repoInfo.Exists,
            Name = repoInfo.Name,
            Description = repoInfo.Description,
            DefaultBranch = repoInfo.DefaultBranch,
            StarCount = repoInfo.StarCount,
            ForkCount = repoInfo.ForkCount,
            Language = repoInfo.Language,
            AvatarUrl = repoInfo.AvatarUrl,
            IsPrivate = repoInfo.IsPrivate,
            GitUrl = gitUrl
        };
    }

    private string GetCurrentUserId()
    {
        var currentUserId = userContext.UserId;
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            throw new UnauthorizedAccessException("User not logged in");
        }

        return currentUserId;
    }

    private async Task<Repository> CreateRepositoryAsync(
        string currentUserId,
        string storedSource,
        string repoName,
        string orgName,
        string branchName,
        string languageCode,
        bool isPublic,
        string? authAccount,
        string? authPassword,
        int starCount,
        int forkCount)
    {
        var exists = await context.Repositories
            .AsNoTracking()
            .Where(r => r.GitUrl == storedSource && !r.IsDeleted)
            .Join(context.RepositoryBranches, r => r.Id, b => b.RepositoryId, (r, b) => b)
            .AnyAsync(b => b.BranchName == branchName);

        if (exists)
        {
            throw new InvalidOperationException("A repository with the same branch already exists for this Git URL. Please do not submit duplicates.");
        }

        var softDeletedRepositories = await context.Repositories
            .Where(r => r.OrgName == orgName && r.RepoName == repoName && r.IsDeleted)
            .ToListAsync();

        if (softDeletedRepositories.Count > 0)
        {
            await ClearRepositoryReferencesAsync(softDeletedRepositories.Select(r => r.Id).ToArray());
            context.Repositories.RemoveRange(softDeletedRepositories);
            await context.SaveChangesAsync();
        }

        var repositoryId = Guid.NewGuid().ToString();
        var repository = new Repository
        {
            Id = repositoryId,
            OwnerUserId = currentUserId,
            GitUrl = storedSource,
            RepoName = repoName,
            OrgName = orgName,
            AuthAccount = authAccount,
            AuthPassword = authPassword,
            IsPublic = isPublic,
            Status = RepositoryStatus.Pending,
            StarCount = starCount,
            ForkCount = forkCount
        };

        var branchId = Guid.NewGuid().ToString();
        var branch = new RepositoryBranch
        {
            Id = branchId,
            RepositoryId = repositoryId,
            BranchName = branchName
        };

        var language = new BranchLanguage
        {
            Id = Guid.NewGuid().ToString(),
            RepositoryBranchId = branchId,
            LanguageCode = languageCode,
            UpdateSummary = string.Empty,
            IsDefault = true
        };

        context.Repositories.Add(repository);
        context.RepositoryBranches.Add(branch);
        context.BranchLanguages.Add(language);

        await context.SaveChangesAsync();
        return repository;
    }

    private async Task ClearRepositoryReferencesAsync(IReadOnlyCollection<string> repositoryIds)
    {
        if (repositoryIds.Count == 0)
        {
            return;
        }

        var repositoryIdArray = repositoryIds.Distinct().ToArray();

        var tokenUsages = await context.TokenUsages
            .Where(usage => usage.RepositoryId != null && repositoryIdArray.Contains(usage.RepositoryId))
            .ToListAsync();
        foreach (var tokenUsage in tokenUsages)
        {
            tokenUsage.RepositoryId = null;
            tokenUsage.UpdateTimestamp();
        }

        var userActivities = await context.UserActivities
            .Where(activity => activity.RepositoryId != null && repositoryIdArray.Contains(activity.RepositoryId))
            .ToListAsync();
        foreach (var userActivity in userActivities)
        {
            userActivity.RepositoryId = null;
            userActivity.UpdateTimestamp();
        }
    }

    private string GetArchiveUploadsDirectory(string currentUserId)
    {
        return Path.Combine(repositoryOptions.Value.RepositoriesDirectory, "_uploads", currentUserId);
    }

    private static string NormalizeBranchName(string? branchName)
    {
        return string.IsNullOrWhiteSpace(branchName) ? "main" : branchName.Trim();
    }

    private static string NormalizeLocalDirectoryPath(string path)
    {
        return Path.GetFullPath(path.Trim());
    }

    private void EnsureLocalPathAllowed(string fullPath)
    {
        var allowedRoots = repositoryOptions.Value.AllowedLocalPathRoots
            .Where(root => !string.IsNullOrWhiteSpace(root))
            .Select(root => Path.GetFullPath(root.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            .ToList();

        if (allowedRoots.Count == 0)
        {
            throw new InvalidOperationException("Local directory import root path is not configured");
        }

        var normalizedPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var isAllowed = allowedRoots.Any(root =>
            normalizedPath.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            normalizedPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            normalizedPath.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));

        if (!isAllowed)
        {
            throw new InvalidOperationException("Local directory is not in the allowed import whitelist");
        }
    }
}
