using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// User preference cache entity
/// Periodically aggregate and calculate user preferences
/// </summary>
public class UserPreferenceCache : AggregateRoot<string>
{
    /// <summary>
    /// UserID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Language preference weight（JSONFormat）
    /// For example: {"C#": 0.5, "TypeScript": 0.3, "Python": 0.2}
    /// </summary>
    [StringLength(2000)]
    public string? LanguageWeights { get; set; }

    /// <summary>
    /// Theme preference weight（JSONFormat）
    /// For example: {"web": 0.4, "api": 0.3, "database": 0.3}
    /// </summary>
    [StringLength(2000)]
    public string? TopicWeights { get; set; }

    /// <summary>
    /// Language distribution of user private repositories（JSONFormat）
    /// Extract from repositories added by the user
    /// </summary>
    [StringLength(2000)]
    public string? PrivateRepoLanguages { get; set; }

    /// <summary>
    /// Last calculation time
    /// </summary>
    public DateTime LastCalculatedAt { get; set; } = DateTime.UtcNow;
}
