using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Document File Entity
/// </summary>
public class DocFile : AggregateRoot<string>
{
    /// <summary>
    /// Branch LanguageID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string BranchLanguageId { get; set; } = string.Empty;

    /// <summary>
    /// Document Content
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Source File List（JSON Store in array format）
    /// Record the source code file paths read when generating this document
    /// </summary>
    public string? SourceFiles { get; set; }

    /// <summary>
    /// Branch language navigation property
    /// </summary>
    [ForeignKey("BranchLanguageId")]
    public virtual BranchLanguage? BranchLanguage { get; set; }
}
