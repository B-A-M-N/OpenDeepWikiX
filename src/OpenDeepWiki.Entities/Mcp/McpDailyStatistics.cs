namespace OpenDeepWiki.Entities;

/// <summary>
/// MCP Daily statistics aggregation entity
/// </summary>
public class McpDailyStatistics : AggregateRoot<string>
{
    /// <summary>
    /// Provider ID
    /// </summary>
    public string? McpProviderId { get; set; }

    /// <summary>
    /// Statistical date
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Total requests
    /// </summary>
    public long RequestCount { get; set; }

    /// <summary>
    /// Number of successes
    /// </summary>
    public long SuccessCount { get; set; }

    /// <summary>
    /// Error count
    /// </summary>
    public long ErrorCount { get; set; }

    /// <summary>
    /// Total Time Consumed（millisecond(s)）
    /// </summary>
    public long TotalDurationMs { get; set; }

    /// <summary>
    /// Input Token Total volume
    /// </summary>
    public long InputTokens { get; set; }

    /// <summary>
    /// Output Token Total volume
    /// </summary>
    public long OutputTokens { get; set; }
}
