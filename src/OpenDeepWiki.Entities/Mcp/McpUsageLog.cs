using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// MCP Use log entities
/// </summary>
public class McpUsageLog : AggregateRoot<string>
{
    /// <summary>
    /// User ID（From Bearer Token Parse）
    /// </summary>
    [StringLength(100)]
    public string? UserId { get; set; }

    /// <summary>
    /// Provider ID
    /// </summary>
    [StringLength(100)]
    public string? McpProviderId { get; set; }

    /// <summary>
    /// Called tool name
    /// </summary>
    [Required]
    [StringLength(200)]
    public string ToolName { get; set; } = string.Empty;

    /// <summary>
    /// Request summary
    /// </summary>
    [StringLength(1000)]
    public string? RequestSummary { get; set; }

    /// <summary>
    /// HTTP Status code
    /// </summary>
    public int ResponseStatus { get; set; }

    /// <summary>
    /// Response time consumption（millisecond(s)）
    /// </summary>
    public long DurationMs { get; set; }

    /// <summary>
    /// Input Token Count
    /// </summary>
    public int InputTokens { get; set; }

    /// <summary>
    /// Output Token Count
    /// </summary>
    public int OutputTokens { get; set; }

    /// <summary>
    /// Request IP
    /// </summary>
    [StringLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// Client User-Agent
    /// </summary>
    [StringLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Error information
    /// </summary>
    [StringLength(2000)]
    public string? ErrorMessage { get; set; }
}
