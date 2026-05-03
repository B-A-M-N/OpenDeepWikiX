using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Models.Auth;

/// <summary>
/// Login request
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Email
    /// </summary>
    [Required(ErrorMessage = "Email cannot be empty")]
    [EmailAddress(ErrorMessage = "Email format is incorrect")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Password
    /// </summary>
    [Required(ErrorMessage = "Password cannot be empty")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password length must be between 6-100")]
    public string Password { get; set; } = string.Empty;
}
