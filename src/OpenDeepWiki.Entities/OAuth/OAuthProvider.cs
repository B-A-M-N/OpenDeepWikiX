using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// OAuth2Provider Entity
/// </summary>
public class OAuthProvider : AggregateRoot<string>
{
    /// <summary>
    /// Provider Name（For example：github, google, microsoft, feishu, gitee）
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Provider Display Name
    /// </summary>
    [Required]
    [StringLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// OAuth2Authorization EndpointURL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string AuthorizationUrl { get; set; } = string.Empty;

    /// <summary>
    /// OAuth2Token endpointURL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string TokenUrl { get; set; } = string.Empty;

    /// <summary>
    /// OAuth2User info endpointURL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string UserInfoUrl { get; set; } = string.Empty;

    /// <summary>
    /// OAuth2ClientID
    /// </summary>
    [Required]
    [StringLength(200)]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// OAuth2Client secret（Encrypted storage）
    /// </summary>
    [Required]
    [StringLength(500)]
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// CallbackURL
    /// </summary>
    [Required]
    [StringLength(500)]
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// Authorization Scope（Separate multiple items with spaces）
    /// </summary>
    [StringLength(500)]
    public string? Scope { get; set; }

    /// <summary>
    /// User info mapping configuration（JSONFormat）
    /// </summary>
    /// <example>
    /// {
    ///   "id": "id",
    ///   "name": "name",
    ///   "email": "email",
    ///   "avatar": "avatar_url"
    /// }
    /// </example>
    [StringLength(1000)]
    public string? UserInfoMapping { get; set; }

    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Whether email verification is required
    /// </summary>
    public bool RequireEmailVerification { get; set; } = false;

    /// <summary>
    /// OAuthUser associated collection
    /// </summary>
    [NotMapped]
    public virtual ICollection<UserOAuth> UserOAuths { get; set; } = new List<UserOAuth>();
}
