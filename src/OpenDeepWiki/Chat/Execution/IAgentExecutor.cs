using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Sessions;

namespace OpenDeepWiki.Chat.Execution;

/// <summary>
/// Agent Executor Interface
/// Responsible for processing messages and generating responses
/// </summary>
public interface IAgentExecutor
{
    /// <summary>
    /// Execute Agent Process message
    /// </summary>
    /// <param name="message">User message</param>
    /// <param name="session">Conversation session</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Agent Response</returns>
    Task<AgentResponse> ExecuteAsync(
        IChatMessage message, 
        IChatSession session, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Streaming execution Agent
    /// </summary>
    /// <param name="message">User message</param>
    /// <param name="session">Conversation session</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Agent Response block stream</returns>
    IAsyncEnumerable<AgentResponseChunk> ExecuteStreamAsync(
        IChatMessage message, 
        IChatSession session, 
        CancellationToken cancellationToken = default);
}
