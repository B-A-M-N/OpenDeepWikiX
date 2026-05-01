using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;

namespace OpenDeepWiki.Services.Admin;

/// <summary>
/// Blast radius analysis service implementation
/// </summary>
public class BlastRadiusService : IBlastRadiusService
{
    private readonly IContext _context;
    private readonly RepositoryAnalyzerOptions _options;

    public BlastRadiusService(IContext context, IOptions<RepositoryAnalyzerOptions> options)
    {
        _context = context;
        _options = options.Value;
    }

    public async Task<BlastRadiusFindReferencesResult> FindReferencesAsync(
        string repositoryId, string target, int maxResults = 50, CancellationToken cancellationToken = default)
    {
        var repoPath = await ResolveRepositoryPath(repositoryId);
        if (repoPath == null)
            return new BlastRadiusFindReferencesResult { Success = false, ErrorMessage = "Repository workspace not found" };

        if (string.IsNullOrWhiteSpace(target))
            return new BlastRadiusFindReferencesResult { Success = false, ErrorMessage = "Target is required" };

        var searchTerms = new List<string> { target };
        var targetFileName = Path.GetFileNameWithoutExtension(target);
        if (!string.IsNullOrEmpty(targetFileName))
        {
            searchTerms.Add(targetFileName);
            searchTerms.Add($"\"{target}\"");
            searchTerms.Add($"'{target}'");
            searchTerms.Add($"from '{target}'");
            searchTerms.Add($"import.*{targetFileName}");
        }

        var results = new List<BlastRadiusReferenceEntry>();
        var extensions = new[] { ".cs", ".ts", ".tsx", ".js", ".jsx", ".py", ".java", ".go", ".rs", ".c", ".cpp", ".h", ".hpp" };

        var files = Directory.EnumerateFiles(repoPath, "*.*", SearchOption.AllDirectories)
            .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Where(f => !f.Contains("/.git/") && !f.Contains("\\.git\\"))
            .Take(5000);

        foreach (var file in files)
        {
            if (results.Count >= maxResults) break;

            var relativePath = Path.GetRelativePath(repoPath, file).Replace('\\', '/');
            if (relativePath.Equals(target, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                var lines = await File.ReadAllLinesAsync(file, cancellationToken);
                for (var i = 0; i < lines.Length && results.Count < maxResults; i++)
                {
                    var line = lines[i];
                    foreach (var term in searchTerms)
                    {
                        if (line.Contains(term, StringComparison.OrdinalIgnoreCase))
                        {
                            results.Add(new BlastRadiusReferenceEntry
                            {
                                File = relativePath,
                                Line = i + 1,
                                Content = line.Trim().Length > 200 ? line.Trim().Substring(0, 200) + "..." : line.Trim(),
                                MatchedTerm = term
                            });
                            break;
                        }
                    }
                }
            }
            catch { /* skip unreadable files */ }
        }

        var repo = await _context.Repositories.FirstOrDefaultAsync(r => r.Id == repositoryId && !r.IsDeleted, cancellationToken);
        return new BlastRadiusFindReferencesResult
        {
            Success = true,
            Repository = repo != null ? $"{repo.OrgName}/{repo.RepoName}" : repositoryId,
            Target = target,
            MatchCount = results.Count,
            Results = results
        };
    }

    public async Task<BlastRadiusFileDependenciesResult> GetFileDependenciesAsync(
        string repositoryId, string filePath, CancellationToken cancellationToken = default)
    {
        var repoPath = await ResolveRepositoryPath(repositoryId);
        if (repoPath == null)
            return new BlastRadiusFileDependenciesResult { Success = false, ErrorMessage = "Repository workspace not found" };

        if (string.IsNullOrWhiteSpace(filePath))
            return new BlastRadiusFileDependenciesResult { Success = false, ErrorMessage = "File path is required" };

        var fullPath = Path.GetFullPath(Path.Combine(repoPath, filePath));
        if (!fullPath.StartsWith(repoPath, StringComparison.OrdinalIgnoreCase))
            return new BlastRadiusFileDependenciesResult { Success = false, ErrorMessage = "Invalid file path" };

        if (!File.Exists(fullPath))
            return new BlastRadiusFileDependenciesResult { Success = false, ErrorMessage = $"File '{filePath}' not found" };

        var dependencies = new List<BlastRadiusDependencyEntry>();
        var content = await File.ReadAllTextAsync(fullPath, cancellationToken);
        var lines = content.Split('\n');
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith("//") || line.StartsWith("#") || line.StartsWith("/*") || line.StartsWith("*")) continue;

            BlastRadiusDependencyEntry? dep = null;

            if (extension == ".cs")
                dep = ParseCSharpImport(line, i + 1);
            else if (extension == ".ts" || extension == ".tsx" || extension == ".js" || extension == ".jsx")
                dep = ParseJavaScriptImport(line, i + 1);
            else if (extension == ".py")
                dep = ParsePythonImport(line, i + 1);
            else if (extension == ".go")
                dep = ParseGoImport(line, lines, ref i);
            else if (extension == ".rs")
                dep = ParseRustImport(line, i + 1);
            else if (extension == ".c" || extension == ".cpp" || extension == ".h" || extension == ".hpp")
                dep = ParseCImport(line, i + 1);

            if (dep != null)
                dependencies.Add(dep);
        }

        var repo = await _context.Repositories.FirstOrDefaultAsync(r => r.Id == repositoryId && !r.IsDeleted, cancellationToken);
        return new BlastRadiusFileDependenciesResult
        {
            Success = true,
            Repository = repo != null ? $"{repo.OrgName}/{repo.RepoName}" : repositoryId,
            File = filePath,
            DependencyCount = dependencies.Count,
            Dependencies = dependencies
        };
    }

    public async Task<BlastRadiusResult> GetBlastRadiusAsync(
        string repositoryId, string filePath, int maxDepth = 3, int maxResults = 100, CancellationToken cancellationToken = default)
    {
        var repoPath = await ResolveRepositoryPath(repositoryId);
        if (repoPath == null)
            return new BlastRadiusResult { Success = false, ErrorMessage = "Repository workspace not found" };

        if (string.IsNullOrWhiteSpace(filePath))
            return new BlastRadiusResult { Success = false, ErrorMessage = "File path is required" };

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string file, int depth)>();
        var results = new List<BlastRadiusEntry>();

        queue.Enqueue((filePath, 0));
        visited.Add(filePath);

        var extensions = new[] { ".cs", ".ts", ".tsx", ".js", ".jsx", ".py", ".java", ".go", ".rs", ".c", ".cpp", ".h", ".hpp" };
        var allFiles = Directory.EnumerateFiles(repoPath, "*.*", SearchOption.AllDirectories)
            .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Where(f => !f.Contains("/.git/") && !f.Contains("\\.git\\"))
            .ToList();

        while (queue.Count > 0 && results.Count < maxResults)
        {
            var (currentFile, depth) = queue.Dequeue();
            if (maxDepth >= 0 && depth > maxDepth) continue;

            var searchTerms = new[] {
                Path.GetFileName(currentFile),
                Path.GetFileNameWithoutExtension(currentFile),
                currentFile.Replace('\\', '/')
            };

            foreach (var file in allFiles)
            {
                if (results.Count >= maxResults) break;

                var relativePath = Path.GetRelativePath(repoPath, file).Replace('\\', '/');
                if (visited.Contains(relativePath)) continue;
                if (relativePath.Equals(currentFile, StringComparison.OrdinalIgnoreCase)) continue;

                try
                {
                    var lines = await File.ReadAllLinesAsync(file, cancellationToken);
                    var hasReference = false;
                    var matchedLine = 0;
                    var matchedContent = "";

                    foreach (var line in lines.Select((l, idx) => new { Line = l, Index = idx }))
                    {
                        foreach (var term in searchTerms)
                        {
                            if (line.Line.Contains(term, StringComparison.OrdinalIgnoreCase))
                            {
                                hasReference = true;
                                matchedLine = line.Index + 1;
                                matchedContent = line.Line.Trim().Length > 150
                                    ? line.Line.Trim().Substring(0, 150) + "..."
                                    : line.Line.Trim();
                                break;
                            }
                        }
                        if (hasReference) break;
                    }

                    if (hasReference)
                    {
                        visited.Add(relativePath);
                        results.Add(new BlastRadiusEntry
                        {
                            FilePath = relativePath,
                            Depth = depth + 1,
                            MatchedLine = matchedLine,
                            MatchedContent = matchedContent,
                            Reason = $"References {Path.GetFileName(currentFile)}"
                        });
                        queue.Enqueue((relativePath, depth + 1));
                    }
                }
                catch { /* skip */ }
            }
        }

        var repo = await _context.Repositories.FirstOrDefaultAsync(r => r.Id == repositoryId && !r.IsDeleted, cancellationToken);
        return new BlastRadiusResult
        {
            Success = true,
            Repository = repo != null ? $"{repo.OrgName}/{repo.RepoName}" : repositoryId,
            ChangedFile = filePath,
            MaxDepth = maxDepth,
            AffectedCount = results.Count,
            AffectedFiles = results.OrderBy(r => r.Depth).ThenBy(r => r.FilePath).ToList()
        };
    }

    // --- Language-specific import parsers ---

    private static BlastRadiusDependencyEntry? ParseCSharpImport(string line, int lineNumber)
    {
        if (line.StartsWith("using ") && line.Contains(";"))
        {
            var content = line.Substring(5).Trim();
            content = content.Replace(";", "").Replace("static ", "").Trim();
            return new BlastRadiusDependencyEntry { Type = "using", Name = content, LineNumber = lineNumber };
        }
        return null;
    }

    private static BlastRadiusDependencyEntry? ParseJavaScriptImport(string line, int lineNumber)
    {
        if (line.StartsWith("import ") || line.Contains("require("))
        {
            var match = Regex.Match(line, @"(?:from\s+['""]([^'""]+)['""]|require\(['""]([^'""]+)['""])");
            if (match.Success)
            {
                var module = match.Groups[1].Value ?? match.Groups[2].Value;
                return new BlastRadiusDependencyEntry { Type = "import", Name = module, LineNumber = lineNumber, RawLine = line.Trim() };
            }
        }
        return null;
    }

    private static BlastRadiusDependencyEntry? ParsePythonImport(string line, int lineNumber)
    {
        if (line.StartsWith("import ") || line.StartsWith("from "))
        {
            return new BlastRadiusDependencyEntry { Type = line.StartsWith("from") ? "from-import" : "import", Name = line.Trim(), LineNumber = lineNumber };
        }
        return null;
    }

    private static BlastRadiusDependencyEntry? ParseGoImport(string line, string[] allLines, ref int currentIndex)
    {
        if (line.Trim() == "import (")
        {
            var imports = new List<string>();
            var idx = currentIndex;
            while (idx < allLines.Length && allLines[idx].Trim() != ")")
            {
                var l = allLines[idx].Trim();
                if (!string.IsNullOrEmpty(l) && l != "(" && !l.StartsWith("//"))
                    imports.Add(l.Replace("\"", "").Trim());
                idx++;
            }
            currentIndex = idx;
            return new BlastRadiusDependencyEntry { Type = "import-block", Name = string.Join(", ", imports), LineNumber = currentIndex };
        }
        if (line.StartsWith("import \""))
        {
            var match = Regex.Match(line, @"""([^""]+)""");
            if (match.Success)
                return new BlastRadiusDependencyEntry { Type = "import", Name = match.Groups[1].Value, LineNumber = currentIndex };
        }
        return null;
    }

    private static BlastRadiusDependencyEntry? ParseRustImport(string line, int lineNumber)
    {
        if (line.StartsWith("use ") || line.StartsWith("extern crate "))
        {
            return new BlastRadiusDependencyEntry { Type = line.StartsWith("use") ? "use" : "extern", Name = line.Trim(), LineNumber = lineNumber };
        }
        return null;
    }

    private static BlastRadiusDependencyEntry? ParseCImport(string line, int lineNumber)
    {
        if (line.StartsWith("#include "))
        {
            var match = Regex.Match(line, @"#include\s+[<""]([^>""]+)[>""]");
            if (match.Success)
                return new BlastRadiusDependencyEntry { Type = "include", Name = match.Groups[1].Value, LineNumber = lineNumber, RawLine = line.Trim() };
        }
        return null;
    }

    // --- Helpers ---

    private async Task<string?> ResolveRepositoryPath(string repositoryId)
    {
        var repo = await _context.Repositories
            .FirstOrDefaultAsync(r => r.Id == repositoryId && !r.IsDeleted);
        if (repo == null) return null;

        var repoPath = Path.Combine(_options.RepositoriesDirectory, repo.OrgName, repo.RepoName, "tree");
        return Directory.Exists(repoPath) ? repoPath : null;
    }
}
