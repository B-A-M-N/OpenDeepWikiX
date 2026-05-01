using Microsoft.EntityFrameworkCore;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;

namespace OpenDeepWiki.Services.Admin;

/// <summary>
/// Blast radius analysis service interface
/// </summary>
public interface IBlastRadiusService
{
    /// <summary>
    /// Find all files that reference a given file, class, or symbol
    /// </summary>
    Task<BlastRadiusFindReferencesResult> FindReferencesAsync(string repositoryId, string target, int maxResults = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get dependencies of a specific file by parsing its import/include/require statements
    /// </summary>
    Task<BlastRadiusFileDependenciesResult> GetFileDependenciesAsync(string repositoryId, string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compute blast radius: given a changed file path, find all files that depend on it (directly or transitively)
    /// </summary>
    Task<BlastRadiusResult> GetBlastRadiusAsync(string repositoryId, string filePath, int maxDepth = 3, int maxResults = 100, CancellationToken cancellationToken = default);
}

// --- Result DTOs ---

public class BlastRadiusFindReferencesResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Repository { get; set; }
    public string? Target { get; set; }
    public int MatchCount { get; set; }
    public List<BlastRadiusReferenceEntry> Results { get; set; } = [];
}

public class BlastRadiusFileDependenciesResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Repository { get; set; }
    public string? File { get; set; }
    public int DependencyCount { get; set; }
    public List<BlastRadiusDependencyEntry> Dependencies { get; set; } = [];
}

public class BlastRadiusResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Repository { get; set; }
    public string? ChangedFile { get; set; }
    public int MaxDepth { get; set; }
    public int AffectedCount { get; set; }
    public List<BlastRadiusEntry> AffectedFiles { get; set; } = [];
}

public class BlastRadiusReferenceEntry
{
    public string File { get; set; } = "";
    public int Line { get; set; }
    public string Content { get; set; } = "";
    public string MatchedTerm { get; set; } = "";
}

public class BlastRadiusDependencyEntry
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public int LineNumber { get; set; }
    public string? RawLine { get; set; }
}

public class BlastRadiusEntry
{
    public string FilePath { get; set; } = "";
    public int Depth { get; set; }
    public int MatchedLine { get; set; }
    public string MatchedContent { get; set; } = "";
    public string Reason { get; set; } = "";
}
