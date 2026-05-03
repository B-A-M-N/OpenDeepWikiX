using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// AI Model configuration entity
/// </summary>
public class ModelConfig : AggregateRoot<string>
{
    /// <summary>
    /// Model display name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Model provider（OpenAI, Anthropic, AzureOpenAI etc. / Wait）
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// ModelID
    /// </summary>
    [Required]
    [StringLength(100)]
    public string ModelId { get; set; } = string.Empty;

    /// <summary>
    /// API Endpoint
    /// </summary>
    [StringLength(500)]
    public string? Endpoint { get; set; }

    /// <summary>
    /// API Key
    /// </summary>
    [StringLength(500)]
    public string? ApiKey { get; set; }

    /// <summary>
    /// Whether it is the default model
    /// </summary>
    public bool IsDefault { get; set; } = false;

    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Model description
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }
}
