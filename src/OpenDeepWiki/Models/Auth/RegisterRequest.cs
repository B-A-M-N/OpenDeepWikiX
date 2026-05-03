using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Models.Auth;

/// <summary>
/// Register request
/// </summary>
public class RegisterRequest
{
    /// <summary>
    /// Username
    /// </summary>
    [Required(ErrorMessage = "Username cannot be empty")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Username length must be between 2 and 50")]
    public string Name { get; set; } = string.Empty;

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
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password length must be between 6 and 100")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Confirm password
    /// </summary>
    [Required(ErrorMessage = "Confirm password cannot be empty")]
    [Compare("Password", ErrorMessage = "The two passwords entered are inconsistent")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
