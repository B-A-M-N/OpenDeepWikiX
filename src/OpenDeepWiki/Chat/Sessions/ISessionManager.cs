namespace OpenDeepWiki.Chat.Sessions;

/// <summary>
/// Session manager interface
/// Responsible for session creation、Find / Search、Update and clean up
/// </summary>
public interface ISessionManager
{
    /// <summary>
    /// Get or create session
    /// If a session for the specified user and platform already exists，Return existing session；Otherwise create a new session
    /// </summary>
    /// <param name="userId">User identifier</param>
    /// <param name="platform">Platform Identification</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Session Instance</returns>
    Task<IChatSession> GetOrCreateSessionAsync(
        string userId, 
        string platform, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Based on sessionIDGet session
    /// </summary>
    /// <param name="sessionId">SessionID</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Session Instance，Return if not exists null</returns>
    Task<IChatSession?> GetSessionAsync(
        string sessionId, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Update session to persistent storage
    /// </summary>
    /// <param name="session">Session Instance</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task UpdateSessionAsync(
        IChatSession session, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Close Session
    /// </summary>
    /// <param name="sessionId">SessionID</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task CloseSessionAsync(
        string sessionId, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Clean up expired sessions
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    Task CleanupExpiredSessionsAsync(CancellationToken cancellationToken = default);
}
