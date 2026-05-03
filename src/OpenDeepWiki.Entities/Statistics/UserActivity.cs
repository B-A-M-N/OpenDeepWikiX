using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// User activity type
/// </summary>
public enum UserActivityType
{
    /// <summary>
    /// Browse repositories
    /// </summary>
    View = 0,

    /// <summary>
    /// Search
    /// </summary>
    Search = 1,

    /// <summary>
    /// Favorite
    /// </summary>
    Bookmark = 2,

    /// <summary>
    /// Subscription
    /// </summary>
    Subscribe = 3,

    /// <summary>
    /// Analyze repository
    /// </summary>
    Analyze = 4
}

/// <summary>
/// User activity record entity
/// Used to record user behavior，Support recommendation algorithms
/// </summary>
public class UserActivity : AggregateRoot<string>
{
    /// <summary>
    /// UserID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// RepositoryID（Optional，Search behavior might not have）
    /// </summary>
    [StringLength(36)]
    public string? RepositoryId { get; set; }

    /// <summary>
    /// Activity type
    /// </summary>
    public UserActivityType ActivityType { get; set; }

    /// <summary>
    /// Activity weight（Used for recommendation algorithms）
    /// View=1, Search=2, Bookmark=3, Subscribe=4, Analyze=5
    /// </summary>
    public int Weight { get; set; } = 1;

    /// <summary>
    /// View duration（second(s)），Only for View Type is valid
    /// </summary>
    public int? Duration { get; set; }

    /// <summary>
    /// Search Keyword，Only for Search Type is valid
    /// </summary>
    [StringLength(500)]
    public string? SearchQuery { get; set; }

    /// <summary>
    /// Related languages（Used for language preference statistics）
    /// </summary>
    [StringLength(50)]
    public string? Language { get; set; }

    /// <summary>
    /// User navigation property
    /// </summary>
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    /// <summary>
    /// Repository navigation property
    /// </summary>
    [ForeignKey("RepositoryId")]
    public virtual Repository? Repository { get; set; }
}
