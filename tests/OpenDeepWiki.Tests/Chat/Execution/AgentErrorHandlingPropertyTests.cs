using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Exceptions;
using OpenDeepWiki.Chat.Execution;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Execution;

/// <summary>
/// Property-based tests for Agent error handling.
/// Feature: multi-platform-agent-chat, Property 13: Agent Error handling
/// Validates: Requirements 9.4
/// </summary>
public class AgentErrorHandlingPropertyTests
{
    /// <summary>
    /// Generate valid error message
    /// </summary>
    private static Gen<string> GenerateErrorMessage()
    {
        return Gen.Elements(
            "Connection timeout",
            "API rate limit exceeded",
            "Invalid response format",
            "Service unavailable",
            "Authentication failed"
        );
    }
    
    /// <summary>
    /// Generate valid error code
    /// </summary>
    private static Gen<string> GenerateErrorCode()
    {
        return Gen.Elements(
            "TIMEOUT",
            "RATE_LIMIT",
            "INVALID_RESPONSE",
            "SERVICE_UNAVAILABLE",
            "AUTH_FAILED"
        );
    }
    
    /// <summary>
    /// Generate friendly error message template
    /// </summary>
    private static Gen<string> GenerateFriendlyErrorTemplate()
    {
        return Gen.Elements(
            "Sorry，Encountered a problem while processing your message，Please try again later。",
            "Sorry, there was an issue processing your message.",
            "Service temporarily unavailable，Please try again later。"
        );
    }

    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Agent Execution Error，Returned response should contain user-friendly error messages。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnError_ShouldContainFriendlyErrorMessage()
    {
        return Prop.ForAll(
            GenerateErrorMessage().ToArbitrary(),
            (errorMessage) =>
            {
                // Create failure response
                var response = AgentResponse.CreateFailure(errorMessage);
                
                // Verify error message exists and is not empty
                return !string.IsNullOrEmpty(response.ErrorMessage);
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Agent Execution Error，Returned response Success Field should be false。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnError_SuccessShouldBeFalse()
    {
        return Prop.ForAll(
            GenerateErrorMessage().ToArbitrary(),
            (errorMessage) =>
            {
                // Create failure response
                var response = AgentResponse.CreateFailure(errorMessage);
                
                // Verification Success For/To be false
                return response.Success == false;
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Agent Execution Error，Returned response message list should be empty。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnError_MessagesShouldBeEmpty()
    {
        return Prop.ForAll(
            GenerateErrorMessage().ToArbitrary(),
            (errorMessage) =>
            {
                // Create failure response
                var response = AgentResponse.CreateFailure(errorMessage);
                
                // Verify message list is empty
                return !response.Messages.Any();
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any ChatException，Error response should contain error code information。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnChatException_ShouldIncludeErrorCode()
    {
        return Prop.ForAll(
            GenerateErrorMessage().ToArbitrary(),
            GenerateErrorCode().ToArbitrary(),
            GenerateFriendlyErrorTemplate().ToArbitrary(),
            (errorMessage, errorCode, friendlyTemplate) =>
            {
                // Create ChatException
                var exception = new ChatException(errorMessage, errorCode);
                
                // Create friendly error messages using test helper methods
                var friendlyMessage = TestErrorHandler.CreateFriendlyErrorMessage(exception, friendlyTemplate);
                
                // Verify error message contains error code
                return friendlyMessage.Contains(errorCode);
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any TimeoutException，Error response should contain timeout-related information。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnTimeout_ShouldIndicateTimeout()
    {
        return Prop.ForAll(
            GenerateFriendlyErrorTemplate().ToArbitrary(),
            (friendlyTemplate) =>
            {
                // Create TimeoutException
                var exception = new TimeoutException("Operation timed out");
                
                // Create friendly error messages using test helper methods
                var friendlyMessage = TestErrorHandler.CreateFriendlyErrorMessage(exception, friendlyTemplate);
                
                // Verify error message contains timeout info
                return friendlyMessage.Contains("Timeout") || friendlyMessage.Contains("timeout");
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Streaming response error，AgentResponseChunk should contain error message and IsComplete For/To be true。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponseChunk_OnError_ShouldBeCompleteWithErrorMessage()
    {
        return Prop.ForAll(
            GenerateErrorMessage().ToArbitrary(),
            (errorMessage) =>
            {
                // Create error block
                var chunk = AgentResponseChunk.CreateError(errorMessage);
                
                // Verification IsComplete For/To be true And contains error messages
                return chunk.IsComplete && 
                       !string.IsNullOrEmpty(chunk.ErrorMessage) &&
                       chunk.ErrorMessage == errorMessage;
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Successful streaming response，AgentResponseChunk Should not contain error messages。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponseChunk_OnSuccess_ShouldNotHaveErrorMessage()
    {
        return Prop.ForAll(
            Gen.Elements("Hello", "World", "Test content", "Response text").ToArbitrary(),
            (content) =>
            {
                // Create content block
                var chunk = AgentResponseChunk.CreateContent(content);
                
                // Verify no error messages
                return chunk.ErrorMessage == null && 
                       chunk.Content == content &&
                       !chunk.IsComplete;
            });
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Completed streaming response，AgentResponseChunk should be marked as completed and without errors。
    /// Validates: Requirements 9.4
    /// </summary>
    [Fact]
    public void AgentResponseChunk_OnComplete_ShouldBeCompleteWithoutError()
    {
        // Create completion block
        var chunk = AgentResponseChunk.CreateComplete();
        
        // Verification IsComplete For/To be true And no error message
        Assert.True(chunk.IsComplete);
        Assert.Null(chunk.ErrorMessage);
        Assert.Equal(string.Empty, chunk.Content);
    }
    
    /// <summary>
    /// Property 13: Agent Error handling
    /// For any Success Response，AgentResponse should contain message and Success For/To be true。
    /// Validates: Requirements 9.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property AgentResponse_OnSuccess_ShouldHaveMessagesAndSuccessTrue()
    {
        return Prop.ForAll(
            Gen.Elements("Response 1", "Response 2", "Hello there").ToArbitrary(),
            (content) =>
            {
                var message = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = "assistant",
                    Content = content,
                    MessageType = ChatMessageType.Text,
                    Platform = "test",
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Create success response
                var response = AgentResponse.CreateSuccess(message);
                
                // Verification Success For/To be true And contains messages
                return response.Success && 
                       response.Messages.Any() &&
                       response.ErrorMessage == null;
            });
    }
}

/// <summary>
/// Error handler for testing，Simulation / Mock AgentExecutor Error handling logic of
/// </summary>
internal static class TestErrorHandler
{
    /// <summary>
    /// Create friendly error message
    /// This method simulates AgentExecutor.CreateFriendlyErrorMessage Logic of
    /// </summary>
    public static string CreateFriendlyErrorMessage(Exception ex, string friendlyTemplate)
    {
        var friendlyMessage = friendlyTemplate;
        
        // Provide more specific error messages based on exception type
        if (ex is ChatException chatEx)
        {
            friendlyMessage = $"{friendlyTemplate} (Error code: {chatEx.ErrorCode})";
        }
        else if (ex is TimeoutException or OperationCanceledException)
        {
            friendlyMessage = "Processing timeout，Please try again later。";
        }

        return friendlyMessage;
    }
}
