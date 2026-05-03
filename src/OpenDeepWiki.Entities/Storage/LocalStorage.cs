using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Local storage entity（Used for storing files）
/// </summary>
public class LocalStorage : AggregateRoot<string>
{
    /// <summary>
    /// File Name
    /// </summary>
    [Required]
    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// File Extension
    /// </summary>
    [Required]
    [StringLength(50)]
    public string FileExtension { get; set; } = string.Empty;

    /// <summary>
    /// File Size（Byte）
    /// </summary>
    public long FileSize { get; set; } = 0;

    /// <summary>
    /// File Type（MIMEType）
    /// </summary>
    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// File storage path（Relative path）
    /// </summary>
    [Required]
    [StringLength(500)]
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// File Hash Value（MD5/SHA256）
    /// </summary>
    [StringLength(128)]
    public string? FileHash { get; set; }

    /// <summary>
    /// File Classification（For example：avatar, document, image, video, audio）
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// UploaderID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string UploaderId { get; set; } = string.Empty;

    /// <summary>
    /// Associated BusinessID（For example：UserID、RepositoryIDetc. / Wait）
    /// </summary>
    [StringLength(36)]
    public string? BusinessId { get; set; }

    /// <summary>
    /// Associated Business Type（For example：User, Warehouse, Document）
    /// </summary>
    [StringLength(50)]
    public string? BusinessType { get; set; }

    /// <summary>
    /// File Status：0-Temporary，1-Permanent / Forever，2-Deleted
    /// </summary>
    public int Status { get; set; } = 1;

    /// <summary>
    /// Whether it is publicly accessible
    /// </summary>
    public bool IsPublic { get; set; } = false;

    /// <summary>
    /// Access frequency
    /// </summary>
    public int AccessCount { get; set; } = 0;

    /// <summary>
    /// Last access time
    /// </summary>
    public DateTime? LastAccessAt { get; set; }

    /// <summary>
    /// Expiration time（Temporary file）
    /// </summary>
    public DateTime? ExpiredAt { get; set; }

    /// <summary>
    /// Metadata（JSONFormat，Store custom attributes）
    /// </summary>
    [StringLength(2000)]
    public string? Metadata { get; set; }

    /// <summary>
    /// User entity navigation property（Uploader）
    /// </summary>
    [ForeignKey("UploaderId")]
    public virtual User? Uploader { get; set; }

    /// <summary>
    /// Mark as deleted
    /// </summary>
    public override void MarkAsDeleted()
    {
        base.MarkAsDeleted();
        Status = 2;
    }

    /// <summary>
    /// Increase visit count
    /// </summary>
    public void IncrementAccessCount()
    {
        AccessCount++;
        LastAccessAt = DateTime.UtcNow;
    }
}
