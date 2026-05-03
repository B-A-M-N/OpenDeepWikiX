namespace OpenDeepWiki.Chat.Abstractions;

/// <summary>
/// Unified message abstract interface
/// </summary>
public interface IChatMessage
{
    /// <summary>
    /// Unique message identifier
    /// </summary>
    string MessageId { get; }
    
    /// <summary>
    /// Sender identifier（Platform UserID）
    /// </summary>
    string SenderId { get; }
    
    /// <summary>
    /// Receiver Identifier（Optional，Used for group chat scenarios）
    /// </summary>
    string? ReceiverId { get; }
    
    /// <summary>
    /// Message content
    /// </summary>
    string Content { get; }
    
    /// <summary>
    /// Message type
    /// </summary>
    ChatMessageType MessageType { get; }
    
    /// <summary>
    /// Platform Source
    /// </summary>
    string Platform { get; }
    
    /// <summary>
    /// Message timestamp
    /// </summary>
    DateTimeOffset Timestamp { get; }
    
    /// <summary>
    /// Additional data（Platform Specific Information）
    /// </summary>
    IDictionary<string, object>? Metadata { get; }
}
