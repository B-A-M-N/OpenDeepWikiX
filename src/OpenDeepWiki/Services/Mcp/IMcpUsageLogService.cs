using OpenDeepWiki.Entities;

namespace OpenDeepWiki.Services.Mcp;

/// <summary>
/// MCP usage log service interface
/// </summary>
public interface IMcpUsageLogService
{
    /// <summary>
    /// Asynchronously record MCP usage logs (non-blocking request)
    /// </summary>
    Task LogUsageAsync(McpUsageLog log);

    /// <summary>
    /// Aggregate logs for a specified date into daily statistics
    /// </summary>
    Task AggregateDailyStatisticsAsync(DateTime date);
}
