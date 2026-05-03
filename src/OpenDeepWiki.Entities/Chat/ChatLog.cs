using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// User question record entity
/// Record conversation content via embedded scripts
/// </summary>
public class ChatLog : AggregateRoot<Guid>
{
    /// <summary>
    /// Associated ApplicationID
    /// </summary>
    [Required]
    [StringLength(64)]
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// User identifier（Optional）
    /// </summary>
    [StringLength(100)]
    public string? UserIdentifier { get; set; }

    /// <summary>
    /// User question content
    /// </summary>
    [Required]
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// AIReply summary
    /// </summary>
    [StringLength(500)]
    public string? AnswerSummary { get; set; }

    /// <summary>
    /// InputTokenQuantity
    /// </summary>
    public int InputTokens { get; set; }

    /// <summary>
    /// OutputTokenQuantity
    /// </summary>
    public int OutputTokens { get; set; }

    /// <summary>
    /// Model used
    /// </summary>
    [StringLength(100)]
    public string? ModelUsed { get; set; }

    /// <summary>
    /// Request source domain
    /// </summary>
    [StringLength(500)]
    public string? SourceDomain { get; set; }
}
