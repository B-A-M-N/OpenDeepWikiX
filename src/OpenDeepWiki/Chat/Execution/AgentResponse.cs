using OpenDeepWiki.Chat.Abstractions;

namespace OpenDeepWiki.Chat.Execution;

/// <summary>
/// Agent Response
/// </summary>
/// <param name="Success">Whether it was successful</param>
/// <param name="Messages">Response message list</param>
/// <param name="ErrorMessage">Error message（If failed）</param>
public record AgentResponse(
    bool Success,
    IEnumerable<IChatMessage> Messages,
    string? ErrorMessage = null
)
{
    /// <summary>
    /// Create success response
    /// </summary>
    public static AgentResponse CreateSuccess(IEnumerable<IChatMessage> messages)
        => new(true, messages);
    
    /// <summary>
    /// Create success response（Single message）
    /// </summary>
    public static AgentResponse CreateSuccess(IChatMessage message)
        => new(true, new[] { message });
    
    /// <summary>
    /// Create failure response
    /// </summary>
    public static AgentResponse CreateFailure(string errorMessage)
        => new(false, Enumerable.Empty<IChatMessage>(), errorMessage);
}

/// <summary>
/// Agent Response block / chunk（Streaming）
/// </summary>
/// <param name="Content">Content Block</param>
/// <param name="IsComplete">Whether it is completed</param>
/// <param name="ErrorMessage">Error message（If there is）</param>
public record AgentResponseChunk(
    string Content,
    bool IsComplete,
    string? ErrorMessage = null
)
{
    /// <summary>
    /// Create content block
    /// </summary>
    public static AgentResponseChunk CreateContent(string content)
        => new(content, false);
    
    /// <summary>
    /// Create completion block
    /// </summary>
    public static AgentResponseChunk CreateComplete()
        => new(string.Empty, true);
    
    /// <summary>
    /// Create error block
    /// </summary>
    public static AgentResponseChunk CreateError(string errorMessage)
        => new(string.Empty, true, errorMessage);
}
