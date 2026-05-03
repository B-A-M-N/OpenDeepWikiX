namespace OpenDeepWiki.Chat.Queue;

/// <summary>
/// Queue message type
/// </summary>
public enum QueuedMessageType
{
    /// <summary>
    /// Inbound Message（Receive from platform）
    /// </summary>
    Incoming,
    
    /// <summary>
    /// Outbound Message（Send to platform）
    /// </summary>
    Outgoing,
    
    /// <summary>
    /// Retry message
    /// </summary>
    Retry
}
