namespace OpenDeepWiki.Chat.Exceptions;

/// <summary>
/// Message sending exception
/// </summary>
public class MessageSendException : ProviderException
{
    /// <summary>
    /// MessageID
    /// </summary>
    public string? MessageId { get; }
    
    public MessageSendException(string platform, string? messageId, string message, string errorCode, bool shouldRetry = true)
        : base(platform, message, errorCode, shouldRetry)
    {
        MessageId = messageId;
    }
    
    public MessageSendException(string platform, string? messageId, string message, string errorCode, Exception innerException, bool shouldRetry = true)
        : base(platform, message, errorCode, innerException, shouldRetry)
    {
        MessageId = messageId;
    }
}
