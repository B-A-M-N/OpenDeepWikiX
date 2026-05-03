using OpenDeepWiki.Models.Admin;

namespace OpenDeepWiki.Services.Admin;

/// <summary>
/// Admin side statistics service interface
/// </summary>
public interface IAdminStatisticsService
{
    /// <summary>
    /// Get dashboard statistical data
    /// </summary>
    Task<DashboardStatisticsResponse> GetDashboardStatisticsAsync(int days);

    /// <summary>
    /// Get Token usage statistics
    /// </summary>
    Task<TokenUsageStatisticsResponse> GetTokenUsageStatisticsAsync(int days);
}
