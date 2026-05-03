using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// User-created dialogue application entity
/// Contain / IncludeAppId、AppSecretAnd configuration info，Used for embedding into external websites
/// </summary>
public class ChatApp : AggregateRoot<Guid>
{
    /// <summary>
    /// OwnerID
    /// </summary>
    [Required]
    [StringLength(100)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// App Name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// App Description
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// App IconURL
    /// </summary>
    [StringLength(500)]
    public string? IconUrl { get; set; }

    /// <summary>
    /// Public ApplicationID（Used for embedding scripts）
    /// </summary>
    [Required]
    [StringLength(64)]
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// Server-side verification key
    /// </summary>
    [Required]
    [StringLength(128)]
    public string AppSecret { get; set; } = string.Empty;

    /// <summary>
    /// Whether to enable domain verification
    /// </summary>
    public bool EnableDomainValidation { get; set; } = false;

    /// <summary>
    /// Allowed domains list（JSONArray）
    /// </summary>
    [StringLength(2000)]
    public string? AllowedDomains { get; set; }

    /// <summary>
    /// AIModel provider type（OpenAI、OpenAIResponses、Anthropic）
    /// </summary>
    [Required]
    [StringLength(50)]
    public string ProviderType { get; set; } = "OpenAI";

    /// <summary>
    /// APIKey
    /// </summary>
    [StringLength(500)]
    public string? ApiKey { get; set; }

    /// <summary>
    /// APIBasic / FoundationURL
    /// </summary>
    [StringLength(500)]
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Available model list（JSONArray）
    /// </summary>
    [StringLength(1000)]
    public string? AvailableModels { get; set; }

    /// <summary>
    /// Default Model
    /// </summary>
    [StringLength(100)]
    public string? DefaultModel { get; set; }

    /// <summary>
    /// Requests per minute limit
    /// </summary>
    public int? RateLimitPerMinute { get; set; }

    /// <summary>
    /// Whether it is activated
    /// </summary>
    public bool IsActive { get; set; } = true;
}
