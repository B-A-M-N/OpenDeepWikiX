namespace OpenDeepWiki.Chat.Exceptions;

/// <summary>
/// Provider Exception
/// </summary>
public class ProviderException : ChatException
{
    /// <summary>
    /// Platform Identification
    /// </summary>
    public string Platform { get; }
    
    public ProviderException(string platform, string message, string errorCode, bool shouldRetry = false)
        : base(message, errorCode, shouldRetry)
    {
        Platform = platform;
    }
    
    public ProviderException(string platform, string message, string errorCode, Exception innerException, bool shouldRetry = false)
        : base(message, errorCode, innerException, shouldRetry)
    {
        Platform = platform;
    }
}
