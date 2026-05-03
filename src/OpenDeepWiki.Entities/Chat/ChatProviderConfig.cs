using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Provider Configuration entity
/// Store access configuration for each platform
/// </summary>
public class ChatProviderConfig : AggregateRoot<Guid>
{
    /// <summary>
    /// Platform Identification
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Platform { get; set; } = string.Empty;

    /// <summary>
    /// Display name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Configuration data（EncryptionJSON）
    /// </summary>
    [Required]
    public string ConfigData { get; set; } = string.Empty;

    /// <summary>
    /// Webhook URL
    /// </summary>
    [StringLength(500)]
    public string? WebhookUrl { get; set; }

    /// <summary>
    /// Message sending interval（millisecond(s)）
    /// </summary>
    public int MessageInterval { get; set; } = 500;

    /// <summary>
    /// Maximum retries
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
}
