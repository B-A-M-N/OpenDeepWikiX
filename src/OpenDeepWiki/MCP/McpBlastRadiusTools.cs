using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;

namespace OpenDeepWiki.MCP;

/// <summary>
/// Partial class adding blast-radius and dependency analysis MCP tools.
/// </summary>
public partial class McpRepositoryTools
{
    [McpServerTool, Description("Find all files that reference a given file, class, or symbol. Essential for blast radius analysis.")]
    public static async Task<string> FindReferences(
        IContext context,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("File path, class name, or symbol to find references to.")] string target,
        [Description("Maximum number of results to return (default: 50)")] int maxResults = 50,
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (string.IsNullOrWhiteSpace(target))
            return JsonSerializer.Serialize(new { error = true, message = "Target is required" });

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (!Directory.Exists(repoPath))
            return JsonSerializer.Serialize(new { error = true, message = "Repository workspace not found on server" });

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

        var results = new List<ReferenceMatch>();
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
                            results.Add(new ReferenceMatch
                            {
                                FilePath = relativePath,
                                LineNumber = i + 1,
                                LineContent = line.Trim().Length > 200 ? line.Trim().Substring(0, 200) + "..." : line.Trim(),
                                MatchedTerm = term
                            });
                            break;
                        }
                    }
                }
            }
            catch { /* skip unreadable files */ }
        }

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            target,
            matchCount = results.Count,
            results = results.Select(r => new
            {
                file = r.FilePath,
                line = r.LineNumber,
                content = r.LineContent,
                matchedTerm = r.MatchedTerm
            })
        });
    }

    [McpServerTool, Description("Get dependencies of a specific file by parsing its import/include/require statements.")]
    public static async Task<string> GetFileDependencies(
        IContext context,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("Relative file path from repository root")] string filePath,
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (string.IsNullOrWhiteSpace(filePath))
            return JsonSerializer.Serialize(new { error = true, message = "File path is required" });

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        var fullPath = Path.GetFullPath(Path.Combine(repoPath, filePath));

        if (!fullPath.StartsWith(repoPath, StringComparison.OrdinalIgnoreCase))
            return JsonSerializer.Serialize(new { error = true, message = "Invalid file path" });

        if (!File.Exists(fullPath))
            return JsonSerializer.Serialize(new { error = true, message = $"File '{filePath}' not found" });

        var dependencies = new List<DependencyInfo>();
        var content = await File.ReadAllTextAsync(fullPath, cancellationToken);
        var lines = content.Split('\n');
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith("//") || line.StartsWith("#") || line.StartsWith("/*") || line.StartsWith("*")) continue;

            DependencyInfo? dep = null;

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

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            file = filePath,
            dependencyCount = dependencies.Count,
            dependencies
        });
    }

    [McpServerTool, Description("Compute blast radius: given a changed file path, find all files that depend on it (directly or transitively).")]
    public static async Task<string> GetBlastRadius(
        IContext context,
        McpServer mcpServer,
        IOptions<RepositoryAnalyzerOptions> repoOptions,
        [Description("File path (relative to repo root) that is being changed")] string filePath,
        [Description("Maximum depth to traverse (default: 3, use -1 for unlimited)")] int maxDepth = 3,
        [Description("Maximum number of results (default: 100)")] int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        var repositoryScopeError = ValidateAndResolveRepositoryScope(mcpServer, out var resolvedOwner, out var resolvedName);
        if (repositoryScopeError != null)
            return JsonSerializer.Serialize(new { error = true, message = repositoryScopeError });

        if (string.IsNullOrWhiteSpace(filePath))
            return JsonSerializer.Serialize(new { error = true, message = "File path is required" });

        var repoPath = BuildRepositoryPath(repoOptions.Value, resolvedOwner!, resolvedName!);
        if (!Directory.Exists(repoPath))
            return JsonSerializer.Serialize(new { error = true, message = "Repository workspace not found on server" });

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

        return JsonSerializer.Serialize(new
        {
            repository = $"{resolvedOwner}/{resolvedName}",
            changedFile = filePath,
            maxDepth,
            affectedCount = results.Count,
            affectedFiles = results
                .OrderBy(r => r.Depth)
                .ThenBy(r => r.FilePath)
                .Select(r => new
                {
                    file = r.FilePath,
                    depth = r.Depth,
                    line = r.MatchedLine,
                    snippet = r.MatchedContent,
                    reason = r.Reason
                })
        });
    }

    // --- Language-specific import parsers ---

    private static DependencyInfo? ParseCSharpImport(string line, int lineNumber)
    {
        if (line.StartsWith("using ") && line.Contains(";"))
        {
            var content = line.Substring(5).Trim();
            content = content.Replace(";", "").Replace("static ", "").Trim();
            return new DependencyInfo { Type = "using", Name = content, LineNumber = lineNumber };
        }
        return null;
    }

    private static DependencyInfo? ParseJavaScriptImport(string line, int lineNumber)
    {
        if (line.StartsWith("import ") || line.Contains("require("))
        {
            var match = Regex.Match(line, @"(?:from\s+['""]([^'""]+)['""]|require\(['""]([^'""]+)['""])");
            if (match.Success)
            {
                var module = match.Groups[1].Value ?? match.Groups[2].Value;
                return new DependencyInfo { Type = "import", Name = module, LineNumber = lineNumber, RawLine = line.Trim() };
            }
        }
        return null;
    }

    private static DependencyInfo? ParsePythonImport(string line, int lineNumber)
    {
        if (line.StartsWith("import ") || line.StartsWith("from "))
        {
            return new DependencyInfo { Type = line.StartsWith("from") ? "from-import" : "import", Name = line.Trim(), LineNumber = lineNumber };
        }
        return null;
    }

    private static DependencyInfo? ParseGoImport(string line, string[] allLines, ref int currentIndex)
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
            return new DependencyInfo { Type = "import-block", Name = string.Join(", ", imports), LineNumber = currentIndex };
        }
        if (line.StartsWith("import \""))
        {
            var match = Regex.Match(line, @"""([^""]+)""");
            if (match.Success)
                return new DependencyInfo { Type = "import", Name = match.Groups[1].Value, LineNumber = currentIndex };
        }
        return null;
    }

    private static DependencyInfo? ParseRustImport(string line, int lineNumber)
    {
        if (line.StartsWith("use ") || line.StartsWith("extern crate "))
        {
            return new DependencyInfo { Type = line.StartsWith("use") ? "use" : "extern", Name = line.Trim(), LineNumber = lineNumber };
        }
        return null;
    }

    private static DependencyInfo? ParseCImport(string line, int lineNumber)
    {
        if (line.StartsWith("#include "))
        {
            var rest = line.Substring(9).TrimStart();
            if (rest.Length >= 3)
            {
                char open = rest[0];
                char close = open == '<' ? '>' : (open == '"' ? '"' : '\0');
                if (close != 0)
                {
                    var idx = rest.IndexOf(close, 1);
                    if (idx > 1)
                    {
                        return new DependencyInfo
                        {
                            Type = "include",
                            Name = rest.Substring(1, idx - 1),
                            LineNumber = lineNumber,
                            RawLine = line.Trim()
                        };
                    }
                }
            }
        }
        return null;
    }

    // --- Private helper classes ---

    private sealed class ReferenceMatch
    {
        public string FilePath { get; init; } = string.Empty;
        public int LineNumber { get; init; }
        public string LineContent { get; init; } = string.Empty;
        public string MatchedTerm { get; init; } = string.Empty;
    }

    private sealed class DependencyInfo
    {
        public string Type { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public int LineNumber { get; init; }
        public string? RawLine { get; init; }
    }

    private sealed class BlastRadiusEntry
    {
        public string FilePath { get; init; } = string.Empty;
        public int Depth { get; init; }
        public int MatchedLine { get; init; }
        public string MatchedContent { get; init; } = string.Empty;
        public string Reason { get; init; } = string.Empty;
    }
}
