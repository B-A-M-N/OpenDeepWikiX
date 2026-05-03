using System.Security.Claims;

namespace OpenDeepWiki.Services.Auth;

/// <summary>
/// User context interface for getting current logged-in user information
/// </summary>
public interface IUserContext
{
    /// <summary>
    /// Current user ID, null if not logged in
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Current user name
    /// </summary>
    string? UserName { get; }

    /// <summary>
    /// Current user email
    /// </summary>
    string? Email { get; }

    /// <summary>
    /// Whether authenticated
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Get all Claims of the current user
    /// </summary>
    ClaimsPrincipal? User { get; }
}
