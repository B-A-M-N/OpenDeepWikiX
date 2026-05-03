using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Chat share snapshot entity
/// Used to store dialogue content and metadata when creating shares
/// </summary>
public class ChatShareSnapshot : AggregateRoot<Guid>
{
    /// <summary>
    /// External sharingID（RandomToken）
    /// </summary>
    [Required]
    [StringLength(100)]
    public string ShareId { get; set; } = string.Empty;

    /// <summary>
    /// Share title
    /// </summary>
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Share description
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Share creator（Nullable / Can be empty）
    /// </summary>
    [StringLength(200)]
    public string? CreatedBy { get; set; }

    /// <summary>
    /// Share content snapshot（JSON）
    /// </summary>
    [Required]
    public string SnapshotJson { get; set; } = string.Empty;

    /// <summary>
    /// Share Metadata（JSON）
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Share creation time（UTC）
    /// </summary>
    public new DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Share expiration time（UTC）
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Share revocation time（UTC）
    /// </summary>
    public DateTime? RevokedAt { get; set; }
}
