using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;

namespace OpenDeepWiki.MCP;

/// <summary>
/// MCP tools for cross-repository analysis: search across repos, compare repos,
/// find shared patterns, and get organization-level documentation summaries.
/// These tools do not require a single repository scope — they operate across
/// all accessible repositories in the database.
/// </summary>
[McpServerToolType]
public class McpCrossRepoTools
{
    [McpServerTool, Description("Search documentation across all indexed repositories. Returns matching snippets grouped by repository.")]
    public static async Task<string> SearchAcrossRepos(
        IContext context,
        [Description("Search query or question to answer.")] string query,
        [Description("Maximum results per repository (default: 5, max: 10)")] int maxResultsPerRepo = 5,
        [Description("Maximum repositories to search (default: 10, max: 50)")] int maxRepos = 10,
        [Description("Language code filter (default: en, or 'all' for any)")] string language = "en",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return JsonSerializer.Serialize(new { error = true, message = "Search query is required" });

        if (maxResultsPerRepo <= 0) maxResultsPerRepo = 5;
        if (maxResultsPerRepo > 10) maxResultsPerRepo = 10;
        if (maxRepos <= 0) maxRepos = 10;
        if (maxRepos > 50) maxRepos = 50;

        var normalizedQuery = query.Trim();
        var escapedQuery = normalizedQuery.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var pattern = $"%{escapedQuery}%";

        // Get all non-deleted repos with their branches and languages
        var repos = await context.Repositories
            .Where(r => !r.IsDeleted)
            .OrderByDescending(r => r.ViewCount)
            .Take(maxRepos)
            .ToListAsync(cancellationToken);

        var repoIds = repos.Select(r => r.Id).ToList();

        var branches = await context.RepositoryBranches
            .Where(b => repoIds.Contains(b.RepositoryId) && !b.IsDeleted)
            .ToListAsync(cancellationToken);

        var branchIds = branches.Select(b => b.Id).ToList();

        var languagesQuery = context.BranchLanguages
            .Where(bl => branchIds.Contains(bl.RepositoryBranchId) && !bl.IsDeleted);

        if (!string.Equals(language, "all", StringComparison.OrdinalIgnoreCase))
            languagesQuery = languagesQuery.Where(bl => bl.LanguageCode == language);

        var languages = await languagesQuery.ToListAsync(cancellationToken);

        var languageIds = languages.Select(l => l.Id).ToList();

        // Search docs across all matching languages
        var matchingDocs = await context.DocCatalogs
            .Where(c => languageIds.Contains(c.BranchLanguageId) &&
                        !c.IsDeleted && !string.IsNullOrEmpty(c.DocFileId))
            .Join(context.DocFiles.Where(d => !d.IsDeleted),
                  c => c.DocFileId, d => d.Id,
                  (c, d) => new { Catalog = c, DocFile = d })
            .Where(x => EF.Functions.Like(x.DocFile.Content, pattern)
                     || EF.Functions.Like(x.Catalog.Title, pattern))
            .Select(x => new
            {
                x.Catalog.Title,
                x.Catalog.Path,
                x.Catalog.BranchLanguageId,
                x.DocFile.Content
            })
            .Take(maxRepos * maxResultsPerRepo)
            .ToListAsync(cancellationToken);

        // Group by repo
        var langToBranch = languages.ToDictionary(l => l.Id, l => l.RepositoryBranchId);
        var branchToRepo = branches.ToDictionary(b => b.Id, b => b.RepositoryId);
        var repoMap = repos.ToDictionary(r => r.Id);

        var resultsByRepo = new Dictionary<string, List<CrossRepoSearchResult>>();

        foreach (var doc in matchingDocs)
        {
            if (!langToBranch.TryGetValue(doc.BranchLanguageId, out var branchId) ||
                !branchToRepo.TryGetValue(branchId, out var repoId) ||
                !repoMap.TryGetValue(repoId, out var repo))
                continue;

            var repoKey = $"{repo.OrgName}/{repo.RepoName}";
            if (!resultsByRepo.TryGetValue(repoKey, out var list))
            {
                list = new List<CrossRepoSearchResult>();
                resultsByRepo[repoKey] = list;
            }

            if (list.Count >= maxResultsPerRepo) continue;

            var lines = doc.Content.Split('\n');
            var matchLine = -1;
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
                {
                    matchLine = i + 1;
                    break;
                }
            }

            var snippetStart = Math.Max(0, (matchLine > 0 ? matchLine - 1 : 0) - 2);
            var snippet = string.Join("\n", lines.Skip(snippetStart).Take(5));

            list.Add(new CrossRepoSearchResult
            {
                Title = doc.Title,
                Path = doc.Path,
                MatchLine = matchLine,
                Snippet = snippet.Length > 400 ? snippet[..400] + "..." : snippet
            });
        }

        var response = resultsByRepo.Select(kv => new
        {
            repository = kv.Key,
            repoOrg = repoMap.Values.FirstOrDefault(r => $"{r.OrgName}/{r.RepoName}" == kv.Key)?.OrgName,
            repoName = repoMap.Values.FirstOrDefault(r => $"{r.OrgName}/{r.RepoName}" == kv.Key)?.RepoName,
            matchCount = kv.Value.Count,
            results = kv.Value.Select(r => new
            {
                title = r.Title,
                path = r.Path,
                matchLine = r.MatchLine,
                snippet = r.Snippet
            })
        });

        return JsonSerializer.Serialize(new
        {
            query,
            language,
            repositoriesSearched = repos.Count,
            repositoriesWithMatches = resultsByRepo.Count,
            totalMatches = resultsByRepo.Values.Sum(l => l.Count),
            results = response
        });
    }

    [McpServerTool, Description("Compare documentation structure and content between two repos. Useful for finding gaps or differences.")]
    public static async Task<string> CompareRepos(
        IContext context,
        McpServer mcpServer,
        [Description("First repository path (owner/repo)")] string repo1,
        [Description("Second repository path (owner/repo)")] string repo2,
        [Description("Language code (default: en)")] string language = "en",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repo1) || string.IsNullOrWhiteSpace(repo2))
            return JsonSerializer.Serialize(new { error = true, message = "Both repo paths are required (owner/repo format)" });

        var (owner1, name1) = ParseRepoPath(repo1);
        var (owner2, name2) = ParseRepoPath(repo2);

        if (owner1 == null || name1 == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Invalid repo path: {repo1}" });
        if (owner2 == null || name2 == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Invalid repo path: {repo2}" });

        var repository1 = await context.Repositories
            .FirstOrDefaultAsync(r => r.OrgName == owner1 && r.RepoName == name1 && !r.IsDeleted, cancellationToken);
        var repository2 = await context.Repositories
            .FirstOrDefaultAsync(r => r.OrgName == owner2 && r.RepoName == name2 && !r.IsDeleted, cancellationToken);

        if (repository1 == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Repository {owner1}/{name1} not found" });
        if (repository2 == null)
            return JsonSerializer.Serialize(new { error = true, message = $"Repository {owner2}/{name2} not found" });

        var docs1 = await GetRepoDocCatalog(context, repository1.Id, language, cancellationToken);
        var docs2 = await GetRepoDocCatalog(context, repository2.Id, language, cancellationToken);

        var paths1 = docs1.Select(d => d.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var paths2 = docs2.Select(d => d.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var onlyInRepo1 = paths1.Except(paths2).ToList();
        var onlyInRepo2 = paths2.Except(paths1).ToList();
        var commonPaths = paths1.Intersect(paths2).ToList();

        return JsonSerializer.Serialize(new
        {
            repo1 = new { path = $"{owner1}/{name1}", docCount = docs1.Count },
            repo2 = new { path = $"{owner2}/{name2}", docCount = docs2.Count },
            language,
            comparison = new
            {
                commonDocuments = commonPaths.Count,
                onlyInRepo1 = onlyInRepo1.OrderBy(p => p).ToList(),
                onlyInRepo2 = onlyInRepo2.OrderBy(p => p).ToList(),
                commonPaths = commonPaths.OrderBy(p => p).ToList()
            }
        });
    }

    [McpServerTool, Description("Find documentation sections that exist in multiple repositories — useful for identifying shared patterns, conventions, or duplicated efforts.")]
    public static async Task<string> FindSharedPatterns(
        IContext context,
        [Description("Minimum number of repos that must contain the pattern (default: 2)")] int minRepos = 2,
        [Description("Maximum catalogs to analyze (default: 2000)")] int maxCatalogs = 2000,
        [Description("Language code filter (default: en, or 'all')")] string language = "en",
        CancellationToken cancellationToken = default)
    {
        if (minRepos < 2) minRepos = 2;
        if (maxCatalogs <= 0) maxCatalogs = 2000;

        // Get catalogs with their branch -> repo info
        var query = context.DocCatalogs
            .Where(c => !c.IsDeleted && !string.IsNullOrEmpty(c.DocFileId))
            .Join(context.BranchLanguages.Where(bl => !bl.IsDeleted),
                  c => c.BranchLanguageId, bl => bl.Id,
                  (c, bl) => new { Catalog = c, BranchLanguage = bl })
            .Join(context.RepositoryBranches.Where(b => !b.IsDeleted),
                  x => x.BranchLanguage.RepositoryBranchId, b => b.Id,
                  (x, b) => new { x.Catalog, x.BranchLanguage, Branch = b })
            .Join(context.Repositories.Where(r => !r.IsDeleted),
                  x => x.Branch.RepositoryId, r => r.Id,
                  (x, r) => new
                  {
                      x.Catalog.Title,
                      x.Catalog.Path,
                      RepoId = r.Id,
                      RepoPath = $"{r.OrgName}/{r.RepoName}",
                      x.BranchLanguage.LanguageCode
                  });

        if (!string.Equals(language, "all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.LanguageCode == language);

        var entries = query
            .Take(maxCatalogs)
            .ToList();

        // Group by path to find shared patterns
        var pathGroups = entries
            .GroupBy(e => NormalizePath(e.Path))
            .Where(g => g.Count() >= minRepos)
            .OrderByDescending(g => g.Count())
            .Take(50)
            .Select(g => new
            {
                path = g.Key,
                repoCount = g.Count(),
                repositories = g.Select(x => x.RepoPath).OrderBy(r => r).ToList(),
                titles = g.Select(x => x.Title).Distinct().ToList()
            });

        // Group by title similarity
        var titleGroups = entries
            .GroupBy(e => e.Title.Trim().ToLowerInvariant())
            .Where(g => g.Count() >= minRepos && g.Count() <= 100)
            .OrderByDescending(g => g.Count())
            .Take(30)
            .Select(g => new
            {
                title = g.Key,
                repoCount = g.Count(),
                repositories = g.Select(x => x.RepoPath).Distinct().OrderBy(r => r).ToList(),
                paths = g.Select(x => x.Path).Distinct().OrderBy(p => p).ToList()
            });

        return JsonSerializer.Serialize(new
        {
            language,
            totalCatalogsAnalyzed = entries.Count,
            totalReposRepresented = entries.Select(e => e.RepoPath).Distinct().Count(),
            sharedPaths = pathGroups,
            sharedTitles = titleGroups
        });
    }

    [McpServerTool, Description("Get an organization-level summary of all indexed repositories: documentation status, coverage, and recent activity.")]
    public static async Task<string> GetOrganizationSummary(
        IContext context,
        [Description("Filter by organization/owner name (optional)")] string? orgFilter = null,
        [Description("Language code filter (default: en, or 'all')")] string? language = null,
        CancellationToken cancellationToken = default)
    {
        var repoQuery = context.Repositories.Where(r => !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(orgFilter))
            repoQuery = repoQuery.Where(r => EF.Functions.Like(r.OrgName, $"%{orgFilter}%"));

        var repos = await repoQuery
            .OrderBy(r => r.OrgName)
            .ThenBy(r => r.RepoName)
            .ToListAsync(cancellationToken);

        var repoIds = repos.Select(r => r.Id).ToList();

        var branches = await context.RepositoryBranches
            .Where(b => repoIds.Contains(b.RepositoryId) && !b.IsDeleted)
            .Include(b => b.Repository)
            .ToListAsync(cancellationToken);

        var branchIds = branches.Select(b => b.Id).ToList();

        var langQuery = context.BranchLanguages
            .Where(bl => branchIds.Contains(bl.RepositoryBranchId) && !bl.IsDeleted);

        if (!string.IsNullOrWhiteSpace(language) && !string.Equals(language, "all", StringComparison.OrdinalIgnoreCase))
            langQuery = langQuery.Where(bl => bl.LanguageCode == language);

        var languages = await langQuery.ToListAsync(cancellationToken);

        var languageIds = languages.Select(l => l.Id).ToList();

        var catalogCounts = await context.DocCatalogs
            .Where(c => languageIds.Contains(c.BranchLanguageId) && !c.IsDeleted && !string.IsNullOrEmpty(c.DocFileId))
            .GroupBy(c => c.BranchLanguageId)
            .Select(g => new { BranchLanguageId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BranchLanguageId, x => x.Count, cancellationToken);

        // Build per-repo summaries
        var repoSummaries = new List<object>();
        var langToBranch = languages.ToDictionary(l => l.Id, l => l.RepositoryBranchId);
        var branchToRepo = branches.ToDictionary(b => b.Id);

        foreach (var group in branches.GroupBy(b => b.RepositoryId))
        {
            if (!branchToRepo.TryGetValue(group.Key, out _)) continue;
            var repo = branchToRepo[group.Key].Repository;
            if (repo == null) continue;

            var repoLanguages = new List<object>();
            foreach (var branch in group)
            {
                var branchLangs = languages.Where(l => l.RepositoryBranchId == branch.Id).ToList();
                foreach (var lang in branchLangs)
                {
                    catalogCounts.TryGetValue(lang.Id, out var docCount);
                    repoLanguages.Add(new
                    {
                        language = lang.LanguageCode,
                        isDefault = lang.IsDefault,
                        branch = branch.BranchName,
                        documentCount = docCount,
                        mindMapStatus = lang.MindMapStatus.ToString(),
                        lastProcessed = branch.LastProcessedAt
                    });
                }
            }

            repoSummaries.Add(new
            {
                repository = $"{repo.OrgName}/{repo.RepoName}",
                status = repo.Status.ToString(),
                primaryLanguage = repo.PrimaryLanguage,
                description = repo.Description,
                languages = repoLanguages,
                totalDocuments = repoLanguages.Cast<dynamic>().Sum(l => (int)l.documentCount),
                stars = repo.StarCount,
                createdAt = repo.CreatedAt
            });
        }

        // Organization-level aggregates
        var orgGroups = repos.GroupBy(r => r.OrgName).Select(g => new
        {
            organization = g.Key,
            repoCount = g.Count(),
            statuses = g.GroupBy(r => r.Status).ToDictionary(s => s.Key.ToString(), s => s.Count()),
            primaryLanguages = g.Where(r => !string.IsNullOrEmpty(r.PrimaryLanguage))
                                .GroupBy(r => r.PrimaryLanguage)
                                .OrderByDescending(grp => grp.Count())
                                .Take(5)
                                .ToDictionary(l => l.Key!, l => l.Count())
        });

        return JsonSerializer.Serialize(new
        {
            organization = orgFilter ?? "all",
            language = language ?? "all",
            totalRepositories = repos.Count,
            totalBranches = branches.Count,
            totalLanguages = languages.Select(l => l.LanguageCode).Distinct().Count(),
            totalDocuments = catalogCounts.Values.Sum(),
            organizations = orgGroups,
            repositories = repoSummaries
        });
    }

    // --- Helpers ---

    private static (string? owner, string? name) ParseRepoPath(string repoPath)
    {
        var parts = repoPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2) return (null, null);
        return (parts[0], parts[1]);
    }

    private static async Task<List<DocCatalogEntry>> GetRepoDocCatalog(
        IContext context,
        string repoId,
        string language,
        CancellationToken cancellationToken)
    {
        var branches = await context.RepositoryBranches
            .Where(b => b.RepositoryId == repoId && !b.IsDeleted)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        var langQuery = context.BranchLanguages
            .Where(bl => branches.Contains(bl.RepositoryBranchId) &&
                         !bl.IsDeleted &&
                         bl.LanguageCode == language);

        var langIds = await langQuery.Select(bl => bl.Id).ToListAsync(cancellationToken);

        return await context.DocCatalogs
            .Where(c => langIds.Contains(c.BranchLanguageId) && !c.IsDeleted)
            .Select(c => new DocCatalogEntry { Title = c.Title, Path = c.Path, DocFileId = c.DocFileId })
            .ToListAsync(cancellationToken);
    }

    private static string NormalizePath(string path)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        // Remove numeric prefixes like "1-" or "2-" for grouping
        var normalized = parts.Select(p =>
        {
            var idx = p.IndexOf('-');
            if (idx > 0 && p.Substring(0, idx).All(char.IsDigit))
                return p.Substring(idx + 1);
            return p;
        });
        return string.Join('/', normalized).ToLowerInvariant();
    }

    private sealed class CrossRepoSearchResult
    {
        public string Title { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public int MatchLine { get; init; }
        public string Snippet { get; init; } = string.Empty;
    }

    private sealed class DocCatalogEntry
    {
        public string Title { get; init; } = string.Empty;
        public string Path { get; init; } = string.Empty;
        public string? DocFileId { get; init; }
    }
}
