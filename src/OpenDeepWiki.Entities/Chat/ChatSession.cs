using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Conversation session entity
/// Maintain user and Agent Conversation context between
/// </summary>
public class ChatSession : AggregateRoot<Guid>
{
    /// <summary>
    /// User identifier（Platform UserID）
    /// </summary>
    [Required]
    [StringLength(200)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Platform Identification
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Platform { get; set; } = string.Empty;

    /// <summary>
    /// Session Status（Active/Processing/Waiting/Expired/Closed）
    /// </summary>
    [Required]
    [StringLength(20)]
    public string State { get; set; } = "Active";

    /// <summary>
    /// Last active time
    /// </summary>
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Session Metadata（JSON）
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Associated Message History
    /// </summary>
    public virtual ICollection<ChatMessageHistory> Messages { get; set; } = new List<ChatMessageHistory>();
}
