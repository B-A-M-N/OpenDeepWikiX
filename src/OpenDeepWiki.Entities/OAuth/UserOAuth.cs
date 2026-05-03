using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// UserOAuthLogin associated entity
/// </summary>
public class UserOAuth : AggregateRoot<string>
{
    /// <summary>
    /// UserID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// OAuthProviderID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string OAuthProviderId { get; set; } = string.Empty;

    /// <summary>
    /// OAuthProvider UserID（Third-party platform userID）
    /// </summary>
    [Required]
    [StringLength(200)]
    public string OAuthUserId { get; set; } = string.Empty;

    /// <summary>
    /// OAuthProvider User Name
    /// </summary>
    [StringLength(200)]
    public string? OAuthUserName { get; set; }

    /// <summary>
    /// OAuthProvider User Email
    /// </summary>
    [StringLength(200)]
    public string? OAuthUserEmail { get; set; }

    /// <summary>
    /// OAuthProvider User Avatar
    /// </summary>
    [StringLength(500)]
    public string? OAuthUserAvatar { get; set; }

    /// <summary>
    /// Access token（Encrypted storage）
    /// </summary>
    [StringLength(1000)]
    public string? AccessToken { get; set; }

    /// <summary>
    /// Refresh token（Encrypted storage）
    /// </summary>
    [StringLength(1000)]
    public string? RefreshToken { get; set; }

    /// <summary>
    /// Token expiration time
    /// </summary>
    public DateTime? TokenExpiresAt { get; set; }

    /// <summary>
    /// Token scope
    /// </summary>
    [StringLength(500)]
    public string? Scope { get; set; }

    /// <summary>
    /// Token type
    /// </summary>
    [StringLength(50)]
    public string? TokenType { get; set; }

    /// <summary>
    /// Whether it is bound（trueRepresents already bound to an existing user，falseRepresents temporary binding）
    /// </summary>
    public bool IsBound { get; set; } = false;

    /// <summary>
    /// Last login time
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// User entity navigation property
    /// </summary>
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    /// <summary>
    /// OAuthProvider Entity Navigation Property
    /// </summary>
    [ForeignKey("OAuthProviderId")]
    public virtual OAuthProvider? OAuthProvider { get; set; }
}
