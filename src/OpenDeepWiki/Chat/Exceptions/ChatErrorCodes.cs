namespace OpenDeepWiki.Chat.Exceptions;

/// <summary>
/// Chat assistant error code constants
/// Define all conversation-related error codes，Used for unified error handling between frontend and backend
/// Requirements: 11.1, 11.2, 11.3
/// </summary>
public static class ChatErrorCodes
{
    #region Function status error (1xxx)
    
    /// <summary>
    /// Chat assistant function not enabled
    /// </summary>
    public const string FEATURE_DISABLED = "FEATURE_DISABLED";
    
    /// <summary>
    /// Missing feature configuration
    /// </summary>
    public const string CONFIG_MISSING = "CONFIG_MISSING";
    
    #endregion

    #region Model-related error (2xxx)
    
    /// <summary>
    /// Model unavailable
    /// </summary>
    public const string MODEL_UNAVAILABLE = "MODEL_UNAVAILABLE";
    
    /// <summary>
    /// Invalid model configuration
    /// </summary>
    public const string MODEL_CONFIG_INVALID = "MODEL_CONFIG_INVALID";
    
    /// <summary>
    /// No models available
    /// </summary>
    public const string NO_AVAILABLE_MODELS = "NO_AVAILABLE_MODELS";
    
    #endregion

    #region App-related errors (3xxx)
    
    /// <summary>
    /// InvalidAppId
    /// </summary>
    public const string INVALID_APP_ID = "INVALID_APP_ID";
    
    /// <summary>
    /// App not configured with models
    /// </summary>
    public const string APP_MODEL_NOT_CONFIGURED = "APP_MODEL_NOT_CONFIGURED";
    
    /// <summary>
    /// App disabled
    /// </summary>
    public const string APP_DISABLED = "APP_DISABLED";
    
    #endregion

    #region Domain validation error (4xxx)
    
    /// <summary>
    /// Domain name is not in the allowed list
    /// </summary>
    public const string DOMAIN_NOT_ALLOWED = "DOMAIN_NOT_ALLOWED";
    
    /// <summary>
    /// Unable to get request source domain
    /// </summary>
    public const string DOMAIN_UNKNOWN = "DOMAIN_UNKNOWN";
    
    #endregion

    #region Rate limiting error (5xxx)
    
    /// <summary>
    /// Request frequency limit exceeded
    /// </summary>
    public const string RATE_LIMIT_EXCEEDED = "RATE_LIMIT_EXCEEDED";
    
    #endregion

    #region Document related error (6xxx)
    
    /// <summary>
    /// Document does not exist
    /// </summary>
    public const string DOCUMENT_NOT_FOUND = "DOCUMENT_NOT_FOUND";
    
    /// <summary>
    /// Document access denied
    /// </summary>
    public const string DOCUMENT_ACCESS_DENIED = "DOCUMENT_ACCESS_DENIED";
    
    /// <summary>
    /// Repository not found
    /// </summary>
    public const string REPOSITORY_NOT_FOUND = "REPOSITORY_NOT_FOUND";
    
    #endregion

    #region Tool call error (7xxx)
    
    /// <summary>
    /// MCPCall failed
    /// </summary>
    public const string MCP_CALL_FAILED = "MCP_CALL_FAILED";
    
    /// <summary>
    /// Tool execution failed
    /// </summary>
    public const string TOOL_EXECUTION_FAILED = "TOOL_EXECUTION_FAILED";
    
    /// <summary>
    /// Tool does not exist
    /// </summary>
    public const string TOOL_NOT_FOUND = "TOOL_NOT_FOUND";
    
    #endregion

    #region Connection and timeout errors (8xxx)
    
    /// <summary>
    /// Connection failed
    /// </summary>
    public const string CONNECTION_FAILED = "CONNECTION_FAILED";
    
    /// <summary>
    /// Request timeout
    /// </summary>
    public const string REQUEST_TIMEOUT = "REQUEST_TIMEOUT";
    
    /// <summary>
    /// SSEStream interrupted
    /// </summary>
    public const string STREAM_INTERRUPTED = "STREAM_INTERRUPTED";
    
    #endregion

    #region Internal Error (9xxx)
    
    /// <summary>
    /// Internal Server Error
    /// </summary>
    public const string INTERNAL_ERROR = "INTERNAL_ERROR";
    
    /// <summary>
    /// Unknown error
    /// </summary>
    public const string UNKNOWN_ERROR = "UNKNOWN_ERROR";
    
    #endregion

    /// <summary>
    /// Get default message corresponding to error code
    /// </summary>
    /// <param name="errorCode">Error code</param>
    /// <returns>Default error message</returns>
    public static string GetDefaultMessage(string errorCode)
    {
        return errorCode switch
        {
            FEATURE_DISABLED => "Chat assistant function not enabled",
            CONFIG_MISSING => "Missing feature configuration",
            MODEL_UNAVAILABLE => "Model unavailable，Please select another model",
            MODEL_CONFIG_INVALID => "Invalid model configuration",
            NO_AVAILABLE_MODELS => "No models available yet，Please contact administrator for configuration",
            INVALID_APP_ID => "Invalid applicationID",
            APP_MODEL_NOT_CONFIGURED => "App not configuredAIModel",
            APP_DISABLED => "App disabled",
            DOMAIN_NOT_ALLOWED => "Current domain is not in the allowlist",
            DOMAIN_UNKNOWN => "Unable to get request source domain",
            RATE_LIMIT_EXCEEDED => "Request frequency limit exceeded，Please try again later",
            DOCUMENT_NOT_FOUND => "Document does not exist",
            DOCUMENT_ACCESS_DENIED => "Document access denied",
            REPOSITORY_NOT_FOUND => "Repository not found",
            MCP_CALL_FAILED => "MCPTool call failed",
            TOOL_EXECUTION_FAILED => "Tool execution failed",
            TOOL_NOT_FOUND => "Tool does not exist",
            CONNECTION_FAILED => "Connection failed，Please check your network",
            REQUEST_TIMEOUT => "Request timeout，Please try again",
            STREAM_INTERRUPTED => "Data stream interruption，Please try again",
            INTERNAL_ERROR => "Internal server error",
            UNKNOWN_ERROR => "Unknown error",
            _ => "Error occurred"
        };
    }

    /// <summary>
    /// Determine if error is retryable
    /// </summary>
    /// <param name="errorCode">Error code</param>
    /// <returns>Whether it is retryable</returns>
    public static bool IsRetryable(string errorCode)
    {
        return errorCode switch
        {
            CONNECTION_FAILED => true,
            REQUEST_TIMEOUT => true,
            STREAM_INTERRUPTED => true,
            RATE_LIMIT_EXCEEDED => true,
            INTERNAL_ERROR => true,
            _ => false
        };
    }
}
