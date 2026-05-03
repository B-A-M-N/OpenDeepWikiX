using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Providers;

namespace OpenDeepWiki.Chat.Callbacks;

/// <summary>
/// Message callback interface
/// Used to Agent Response sent back to user
/// </summary>
public interface IMessageCallback
{
    /// <summary>
    /// Send message to user
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <param name="userId">Target userID</param>
    /// <param name="message">Message to send</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Send result</returns>
    Task<SendResult> SendAsync(
        string platform, 
        string userId, 
        IChatMessage message, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Batch send messages to users
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <param name="userId">Target userID</param>
    /// <param name="messages">Collection of messages to send</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Send results set</returns>
    Task<IEnumerable<SendResult>> SendBatchAsync(
        string platform, 
        string userId, 
        IEnumerable<IChatMessage> messages, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Send streaming message（Real-time output）
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <param name="userId">Target userID</param>
    /// <param name="contentStream">Content Stream</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Send result stream</returns>
    IAsyncEnumerable<SendResult> SendStreamAsync(
        string platform, 
        string userId, 
        IAsyncEnumerable<string> contentStream, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Track sending status
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Sending status</returns>
    Task<SendStatus> GetSendStatusAsync(
        string messageId, 
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Sending status
/// </summary>
public enum SendStatus
{
    /// <summary>
    /// Waiting to send
    /// </summary>
    Pending,
    
    /// <summary>
    /// Sending
    /// </summary>
    Sending,
    
    /// <summary>
    /// Sent successfully
    /// </summary>
    Sent,
    
    /// <summary>
    /// Sending failed
    /// </summary>
    Failed,
    
    /// <summary>
    /// Retrying
    /// </summary>
    Retrying,
    
    /// <summary>
    /// Unknown
    /// </summary>
    Unknown
}
