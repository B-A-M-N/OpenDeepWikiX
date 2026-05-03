using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// MCP Provider Configuration Entity（Administrator management）
/// </summary>
public class McpProvider : AggregateRoot<string>
{
    /// <summary>
    /// Provider Name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Provider Description
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// MCP Server endpoint address
    /// </summary>
    [Required]
    [StringLength(500)]
    public string ServerUrl { get; set; } = string.Empty;

    /// <summary>
    /// Transfer mode：sse | streamable_http
    /// </summary>
    [Required]
    [StringLength(50)]
    public string TransportType { get; set; } = "streamable_http";

    /// <summary>
    /// Whether user provision is required API Key
    /// </summary>
    public bool RequiresApiKey { get; set; } = true;

    /// <summary>
    /// User acquisition API Key Address of（Administrator fill in）
    /// </summary>
    [StringLength(500)]
    public string? ApiKeyObtainUrl { get; set; }

    /// <summary>
    /// System level API Key（RequiresApiKey=false Automatically included by the system when...）
    /// </summary>
    [StringLength(500)]
    public string? SystemApiKey { get; set; }

    /// <summary>
    /// Associated AI Model configuration ID（FK → ModelConfig）
    /// </summary>
    [StringLength(100)]
    public string? ModelConfigId { get; set; }

    /// <summary>
    /// Request type configured by administrator JSON Array
    /// </summary>
    public string? RequestTypes { get; set; }

    /// <summary>
    /// Allowed exposed tools JSON Array
    /// </summary>
    public string? AllowedTools { get; set; }

    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Sort
    /// </summary>
    public int SortOrder { get; set; } = 0;

    /// <summary>
    /// Provider Icon URL
    /// </summary>
    [StringLength(500)]
    public string? IconUrl { get; set; }

    /// <summary>
    /// Daily request quota（0=Unlimited）
    /// </summary>
    public int MaxRequestsPerDay { get; set; } = 0;
}
