using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Document Directory Entity（Support tree structure）
/// </summary>
public class DocCatalog : AggregateRoot<string>
{
    /// <summary>
    /// Branch LanguageID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string BranchLanguageId { get; set; } = string.Empty;

    /// <summary>
    /// Parent directoryID（null Represents root node）
    /// </summary>
    [StringLength(36)]
    public string? ParentId { get; set; }

    /// <summary>
    /// Directory title
    /// </summary>
    [Required]
    [StringLength(500)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// URL Friendly path，For example "1-overview"
    /// </summary>
    [Required]
    [StringLength(1000)]
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Sort Order
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Associated Document FilesID
    /// </summary>
    [StringLength(36)]
    public string? DocFileId { get; set; }

    /// <summary>
    /// Parent directory navigation property
    /// </summary>
    [ForeignKey("ParentId")]
    public virtual DocCatalog? Parent { get; set; }

    /// <summary>
    /// Subdirectory collection
    /// </summary>
    public virtual ICollection<DocCatalog> Children { get; set; } = new List<DocCatalog>();

    /// <summary>
    /// Branch language navigation property
    /// </summary>
    [ForeignKey("BranchLanguageId")]
    public virtual BranchLanguage? BranchLanguage { get; set; }

    /// <summary>
    /// Document File Navigation Property
    /// </summary>
    [ForeignKey("DocFileId")]
    public virtual DocFile? DocFile { get; set; }
}
