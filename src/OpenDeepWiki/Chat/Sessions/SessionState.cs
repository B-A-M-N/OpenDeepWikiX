namespace OpenDeepWiki.Chat.Sessions;

/// <summary>
/// Session status enumeration
/// </summary>
public enum SessionState
{
    /// <summary>
    /// Active state，Can receive and process messages
    /// </summary>
    Active,
    
    /// <summary>
    /// Processing，Executing Agent
    /// </summary>
    Processing,
    
    /// <summary>
    /// Waiting，Waiting for user response
    /// </summary>
    Waiting,
    
    /// <summary>
    /// Expired，Exceeded configured expiration time
    /// </summary>
    Expired,
    
    /// <summary>
    /// Closed，Session ended
    /// </summary>
    Closed
}
