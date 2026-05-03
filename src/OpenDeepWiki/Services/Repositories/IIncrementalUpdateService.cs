namespace OpenDeepWiki.Services.Repositories;

/// <summary>
/// Incremental update service interface
/// Encapsulates the core business logic of incremental updates
/// </summary>
public interface IIncrementalUpdateService
{
    /// <summary>
    /// Process incremental update for a single repository
    /// </summary>
    /// <param name="repositoryId">Repository ID</param>
    /// <param name="branchId">Branch ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Update result</returns>
    Task<IncrementalUpdateResult> ProcessIncrementalUpdateAsync(
        string repositoryId,
        string branchId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if the repository needs an incremental update
    /// </summary>
    /// <param name="repositoryId">Repository ID</param>
    /// <param name="branchId">Branch ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Whether an update is needed and change information</returns>
    Task<UpdateCheckResult> CheckForUpdatesAsync(
        string repositoryId,
        string branchId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Manually trigger incremental update
    /// </summary>
    /// <param name="repositoryId">Repository ID</param>
    /// <param name="branchId">Branch ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created task ID</returns>
    Task<string> TriggerManualUpdateAsync(
        string repositoryId,
        string branchId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Incremental update result
/// </summary>
public class IncrementalUpdateResult
{
    /// <summary>
    /// Success
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Last processed Commit ID
    /// </summary>
    public string? PreviousCommitId { get; set; }

    /// <summary>
    /// Current Commit ID
    /// </summary>
    public string? CurrentCommitId { get; set; }

    /// <summary>
    /// Changed files count
    /// </summary>
    public int ChangedFilesCount { get; set; }

    /// <summary>
    /// Updated documents count
    /// </summary>
    public int UpdatedDocumentsCount { get; set; }

    /// <summary>
    /// Processing duration
    /// </summary>
    public TimeSpan Duration { get; set; }
}

/// <summary>
/// Update check result
/// </summary>
public class UpdateCheckResult
{
    /// <summary>
    /// Whether update is needed
    /// </summary>
    public bool NeedsUpdate { get; set; }

    /// <summary>
    /// Last processed Commit ID
    /// </summary>
    public string? PreviousCommitId { get; set; }

    /// <summary>
    /// Current Commit ID
    /// </summary>
    public string? CurrentCommitId { get; set; }

    /// <summary>
    /// Changed files list
    /// </summary>
    public string[]? ChangedFiles { get; set; }
}
