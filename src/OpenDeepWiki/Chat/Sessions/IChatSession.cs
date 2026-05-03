using OpenDeepWiki.Chat.Abstractions;

namespace OpenDeepWiki.Chat.Sessions;

/// <summary>
/// Conversation session interface
/// Maintain user and Agent Conversation context between
/// </summary>
public interface IChatSession
{
    /// <summary>
    /// Session unique identifier
    /// </summary>
    string SessionId { get; }
    
    /// <summary>
    /// User identifier
    /// </summary>
    string UserId { get; }
    
    /// <summary>
    /// Platform Identification
    /// </summary>
    string Platform { get; }
    
    /// <summary>
    /// Session Status
    /// </summary>
    SessionState State { get; }
    
    /// <summary>
    /// Conversation history
    /// </summary>
    IReadOnlyList<IChatMessage> History { get; }
    
    /// <summary>
    /// Creation time
    /// </summary>
    DateTimeOffset CreatedAt { get; }
    
    /// <summary>
    /// Last active time
    /// </summary>
    DateTimeOffset LastActivityAt { get; }
    
    /// <summary>
    /// Session Metadata
    /// </summary>
    IDictionary<string, object>? Metadata { get; }
    
    /// <summary>
    /// Add message to history
    /// </summary>
    /// <param name="message">Message to add</param>
    void AddMessage(IChatMessage message);
    
    /// <summary>
    /// Clear history
    /// </summary>
    void ClearHistory();
    
    /// <summary>
    /// Update status
    /// </summary>
    /// <param name="state">New Status</param>
    void UpdateState(SessionState state);
    
    /// <summary>
    /// Update last activity time
    /// </summary>
    void Touch();
}
