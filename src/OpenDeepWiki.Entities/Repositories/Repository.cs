using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Repository processing status
/// </summary>
public enum RepositoryStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

/// <summary>
/// Repository entity
/// </summary>
public class Repository : AggregateRoot<string>
{
    /// <summary>
    /// OwnerID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string OwnerUserId { get; set; } = string.Empty;

    /// <summary>
    /// GitAddress / URL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string GitUrl { get; set; } = string.Empty;

    /// <summary>
    /// Repository source type（Dynamically parse from persisted source field）
    /// </summary>
    [NotMapped]
    public RepositorySourceType SourceType => RepositorySource.Parse(GitUrl).SourceType;

    /// <summary>
    /// Actual source location of the repository（Git URL、Archive path or local directory path）
    /// </summary>
    [NotMapped]
    public string SourceLocation => RepositorySource.Parse(GitUrl).Location;

    /// <summary>
    /// Repository name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string RepoName { get; set; } = string.Empty;

    /// <summary>
    /// Repository organization
    /// </summary>
    [Required]
    [StringLength(100)]
    public string OrgName { get; set; } = string.Empty;

    /// <summary>
    /// Repository account
    /// </summary>
    [StringLength(200)]
    public string? AuthAccount { get; set; }

    /// <summary>
    /// Repository password（Plaintext storage）
    /// </summary>
    [StringLength(500)]
    public string? AuthPassword { get; set; }

    /// <summary>
    /// Whether it is public
    /// </summary>
    public bool IsPublic { get; set; } = true;

    /// <summary>
    /// Repository processing status
    /// </summary>
    public RepositoryStatus Status { get; set; } = RepositoryStatus.Pending;

    /// <summary>
    /// StarQuantity
    /// </summary>
    public int StarCount { get; set; }

    /// <summary>
    /// ForkQuantity
    /// </summary>
    public int ForkCount { get; set; }

    /// <summary>
    /// Number of favorites
    /// </summary>
    public int BookmarkCount { get; set; } = 0;

    /// <summary>
    /// Subscription count
    /// </summary>
    public int SubscriptionCount { get; set; } = 0;

    /// <summary>
    /// View count
    /// </summary>
    public int ViewCount { get; set; } = 0;

    /// <summary>
    /// Main programming language of the repository
    /// </summary>
    [StringLength(50)]
    public string? PrimaryLanguage { get; set; }

    /// <summary>
    /// Update check interval（Minutes）
    /// null Represents using global default value
    /// </summary>
    public int? UpdateIntervalMinutes { get; set; }

    /// <summary>
    /// Last update check time
    /// </summary>
    public DateTime? LastUpdateCheckAt { get; set; }

    /// <summary>
    /// Repository description (from GitHub)
    /// </summary>
    [StringLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// Whether this repository is owned by a department (org import) rather than an individual user.
    /// When true, the repo appears in Organization view only, not in the importing user's "My Repos".
    /// </summary>
    public bool IsDepartmentOwned { get; set; } = false;

    /// <summary>
    /// Owner navigation property
    /// </summary>
    [ForeignKey("OwnerUserId")]
    public virtual User? Owner { get; set; }
}
