using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Models.UserProfile;

/// <summary>
/// Update profile request
/// </summary>
public class UpdateProfileRequest
{
    /// <summary>
    /// Username
    /// </summary>
    [Required(ErrorMessage = "Username cannot be empty")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Username length should be between 2 and 50 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Email
    /// </summary>
    [Required(ErrorMessage = "Email cannot be empty")]
    [EmailAddress(ErrorMessage = "Email format is incorrect")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Phone number
    /// </summary>
    [StringLength(20)]
    public string? Phone { get; set; }

    /// <summary>
    /// Avatar URL
    /// </summary>
    [StringLength(500)]
    public string? Avatar { get; set; }
}

/// <summary>
/// Change password request
/// </summary>
public class ChangePasswordRequest
{
    /// <summary>
    /// Current password
    /// </summary>
    [Required(ErrorMessage = "Current password cannot be empty")]
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>
    /// New password
    /// </summary>
    [Required(ErrorMessage = "New password cannot be empty")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password length should be at least 6 characters")]
    public string NewPassword { get; set; } = string.Empty;

    /// <summary>
    /// Confirm new password
    /// </summary>
    [Required(ErrorMessage = "Confirm password cannot be empty")]
    [Compare("NewPassword", ErrorMessage = "The two passwords entered are inconsistent")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>
/// User settings DTO
/// </summary>
public class UserSettingsDto
{
    /// <summary>
    /// Theme: light, dark, system
    /// </summary>
    public string Theme { get; set; } = "system";

    /// <summary>
    /// Language
    /// </summary>
    public string Language { get; set; } = "en";

    /// <summary>
    /// Whether to enable email notifications
    /// </summary>
    public bool EmailNotifications { get; set; } = true;

    /// <summary>
    /// Whether to enable push notifications
    /// </summary>
    public bool PushNotifications { get; set; } = false;
}
