using OpenDeepWiki.Models.Admin;

namespace OpenDeepWiki.Services.Admin;

/// <summary>
/// Admin side repository service interface
/// </summary>
public interface IAdminRepositoryService
{
    Task<AdminRepositoryListResponse> GetRepositoriesAsync(int page, int pageSize, string? search, int? status);
    Task<AdminRepositoryDto?> GetRepositoryByIdAsync(string id);
    Task<bool> UpdateRepositoryAsync(string id, UpdateRepositoryRequest request);
    Task<bool> DeleteRepositoryAsync(string id);
    Task<bool> UpdateRepositoryStatusAsync(string id, int status);
    
    /// <summary>
    /// Sync statistical information of a single repository (stars, forks, etc.)
    /// </summary>
    Task<SyncStatsResult> SyncRepositoryStatsAsync(string id);
    
    /// <summary>
    /// Batch sync repository statistical information
    /// </summary>
    Task<BatchSyncStatsResult> BatchSyncRepositoryStatsAsync(string[] ids);
    
    /// <summary>
    /// Batch delete repositories
    /// </summary>
    Task<BatchDeleteResult> BatchDeleteRepositoriesAsync(string[] ids);

    /// <summary>
    /// Get repository deep management information (branches, languages, incremental tasks)
    /// </summary>
    Task<AdminRepositoryManagementDto?> GetRepositoryManagementAsync(string id);

    /// <summary>
    /// Admin side triggers full regeneration
    /// </summary>
    Task<AdminRepositoryOperationResult> RegenerateRepositoryAsync(string id);

    /// <summary>
    /// Admin side triggers specified document regeneration
    /// </summary>
    Task<AdminRepositoryOperationResult> RegenerateDocumentAsync(string id, RegenerateRepositoryDocumentRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin side manually updates specified document content
    /// </summary>
    Task<AdminRepositoryOperationResult> UpdateDocumentContentAsync(string id, UpdateRepositoryDocumentContentRequest request, CancellationToken cancellationToken = default);
}
