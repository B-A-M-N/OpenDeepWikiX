using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Token Consumption record entity
/// </summary>
public class TokenUsage : AggregateRoot<string>
{
    /// <summary>
    /// Associated RepositoryID（Optional）
    /// </summary>
    [StringLength(36)]
    public string? RepositoryId { get; set; }

    /// <summary>
    /// Associated UserID（Optional）
    /// </summary>
    [StringLength(36)]
    public string? UserId { get; set; }

    /// <summary>
    /// Input Token Quantity
    /// </summary>
    public int InputTokens { get; set; }

    /// <summary>
    /// Output Token Quantity
    /// </summary>
    public int OutputTokens { get; set; }

    /// <summary>
    /// Model name used
    /// </summary>
    [StringLength(100)]
    public string? ModelName { get; set; }

    /// <summary>
    /// Operation Type（catalog, content, chat etc. / Wait）
    /// </summary>
    [StringLength(50)]
    public string? Operation { get; set; }

    /// <summary>
    /// Record time
    /// </summary>
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Associated repository navigation property
    /// </summary>
    [ForeignKey("RepositoryId")]
    public virtual Repository? Repository { get; set; }

    /// <summary>
    /// Associated user navigation property
    /// </summary>
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}
