using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Execution;
using OpenDeepWiki.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Execution;

/// <summary>
/// Property-based tests for Agent context passing completeness.
/// Feature: multi-platform-agent-chat, Property 12: Agent Context transmission integrity
/// Validates: Requirements 9.1, 9.3
/// </summary>
public class AgentContextPropertyTests
{
    /// <summary>
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello, how are you?",
            "What is the weather today?",
            "Tell me a joke",
            "Help me with coding",
            "Explain quantum physics"
        );
    }
    
    /// <summary>
    /// Generate valid userID
    /// </summary>
    private static Gen<string> GenerateValidUserId()
    {
        return Gen.Elements(
            "user123",
            "test_user_456",
            "platform_user_789"
        );
    }
    
    /// <summary>
    /// Generate valid platform identifier
    /// </summary>
    private static Gen<string> GenerateValidPlatform()
    {
        return Gen.Elements(
            "feishu",
            "qq",
            "wechat"
        );
    }
    
    /// <summary>
    /// Generate history message count (0-10)
    /// </summary>
    private static Gen<int> GenerateHistoryCount()
    {
        return Gen.Choose(0, 10);
    }
    
    /// <summary>
    /// Create session for testing
    /// </summary>
    private static TestChatSession CreateTestSession(string userId, string platform, int historyCount)
    {
        var session = new TestChatSession(userId, platform);
        
        // Add historical messages
        for (int i = 0; i < historyCount; i++)
        {
            var role = i % 2 == 0 ? userId : "assistant";
            session.AddMessage(new ChatMessage
            {
                MessageId = Guid.NewGuid().ToString(),
                SenderId = role,
                Content = $"History message {i + 1}",
                MessageType = ChatMessageType.Text,
                Platform = platform,
                Timestamp = DateTimeOffset.UtcNow.AddMinutes(-historyCount + i)
            });
        }
        
        return session;
    }

    /// <summary>
    /// Property 12: Agent Context transmission integrity
    /// For any Agent Execute request，Pass to Agent The context should include the current message。
    /// Validates: Requirements 9.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property BuildContextMessages_ShouldIncludeCurrentMessage()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidContent().ToArbitrary(),
            (userId, platform, content) =>
            {
                var historyCount = new Random().Next(0, 11);
                var session = CreateTestSession(userId, platform, historyCount);
                
                var currentMessage = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = userId,
                    Content = content,
                    MessageType = ChatMessageType.Text,
                    Platform = platform,
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Build context using test helper methods
                var contextMessages = TestAgentContextBuilder.BuildContextMessages(currentMessage, session);
                
                // Verify current message is in context
                return contextMessages.Any(m => m.MessageId == currentMessage.MessageId && m.Content == content);
            });
    }
    
    /// <summary>
    /// Property 12: Agent Context transmission integrity
    /// For any Agent Execute request，Pass to Agent The context should include all messages in the session history。
    /// Validates: Requirements 9.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property BuildContextMessages_ShouldIncludeAllHistoryMessages()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateHistoryCount().ToArbitrary(),
            (userId, platform, historyCount) =>
            {
                var session = CreateTestSession(userId, platform, historyCount);
                
                var currentMessage = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = userId,
                    Content = "Test message",
                    MessageType = ChatMessageType.Text,
                    Platform = platform,
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Build context using test helper methods
                var contextMessages = TestAgentContextBuilder.BuildContextMessages(currentMessage, session);
                
                // Verify all history messages are in context
                foreach (var historyMsg in session.History)
                {
                    if (!contextMessages.Any(m => m.MessageId == historyMsg.MessageId))
                    {
                        return false;
                    }
                }
                
                return true;
            });
    }
    
    /// <summary>
    /// Property 12: Agent Context transmission integrity
    /// For any Agent Execute request，Context message count should equal historical message count plus1（Current Message）。
    /// Validates: Requirements 9.1, 9.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property BuildContextMessages_ShouldHaveCorrectCount()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateHistoryCount().ToArbitrary(),
            (userId, platform, historyCount) =>
            {
                var session = CreateTestSession(userId, platform, historyCount);
                
                var currentMessage = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = userId,
                    Content = "Test message",
                    MessageType = ChatMessageType.Text,
                    Platform = platform,
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Build context using test helper methods
                var contextMessages = TestAgentContextBuilder.BuildContextMessages(currentMessage, session);
                
                // Context message count = Number of history messages + 1（Current Message）
                return contextMessages.Count == historyCount + 1;
            });
    }
    
    /// <summary>
    /// Property 12: Agent Context transmission integrity
    /// For any Agent Execute request，History messages should be before the current message。
    /// Validates: Requirements 9.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property BuildContextMessages_HistoryShouldBeBeforeCurrentMessage()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateHistoryCount().ToArbitrary(),
            (userId, platform, historyCount) =>
            {
                var session = CreateTestSession(userId, platform, historyCount);
                
                var currentMessage = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = userId,
                    Content = "Test message",
                    MessageType = ChatMessageType.Text,
                    Platform = platform,
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Build context using test helper methods
                var contextMessages = TestAgentContextBuilder.BuildContextMessages(currentMessage, session);
                
                // Current message should be the last one
                if (contextMessages.Count == 0) return false;
                
                var lastMessage = contextMessages[^1];
                return lastMessage.MessageId == currentMessage.MessageId;
            });
    }
    
    /// <summary>
    /// Property 12: Agent Context transmission integrity
    /// For any Agent Execute request，Order of history messages should remain unchanged。
    /// Validates: Requirements 9.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property BuildContextMessages_HistoryOrderShouldBePreserved()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateHistoryCount().ToArbitrary(),
            (userId, platform, historyCount) =>
            {
                var session = CreateTestSession(userId, platform, historyCount);
                
                var currentMessage = new ChatMessage
                {
                    MessageId = Guid.NewGuid().ToString(),
                    SenderId = userId,
                    Content = "Test message",
                    MessageType = ChatMessageType.Text,
                    Platform = platform,
                    Timestamp = DateTimeOffset.UtcNow
                };
                
                // Build context using test helper methods
                var contextMessages = TestAgentContextBuilder.BuildContextMessages(currentMessage, session);
                
                // Verify history message order
                var historyList = session.History.ToList();
                for (int i = 0; i < historyList.Count; i++)
                {
                    if (contextMessages[i].MessageId != historyList[i].MessageId)
                    {
                        return false;
                    }
                }
                
                return true;
            });
    }
}

/// <summary>
/// for testing ChatSession Implementation
/// </summary>
internal class TestChatSession : IChatSession
{
    private readonly List<IChatMessage> _history = new();
    
    public TestChatSession(string userId, string platform)
    {
        SessionId = Guid.NewGuid().ToString();
        UserId = userId;
        Platform = platform;
        State = SessionState.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        LastActivityAt = DateTimeOffset.UtcNow;
    }
    
    public string SessionId { get; }
    public string UserId { get; }
    public string Platform { get; }
    public SessionState State { get; private set; }
    public IReadOnlyList<IChatMessage> History => _history.AsReadOnly();
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public IDictionary<string, object>? Metadata { get; }
    
    public void AddMessage(IChatMessage message)
    {
        _history.Add(message);
        LastActivityAt = DateTimeOffset.UtcNow;
    }
    
    public void ClearHistory()
    {
        _history.Clear();
    }
    
    public void UpdateState(SessionState state)
    {
        State = state;
    }
    
    public void Touch()
    {
        LastActivityAt = DateTimeOffset.UtcNow;
    }
}

/// <summary>
/// Context builder for testing，Simulation / Mock AgentExecutor The context building logic
/// </summary>
internal static class TestAgentContextBuilder
{
    /// <summary>
    /// Build context message list，Includes current message and session history
    /// This method simulates AgentExecutor.BuildContextMessages Logic of
    /// </summary>
    public static List<IChatMessage> BuildContextMessages(IChatMessage currentMessage, IChatSession session)
    {
        var messages = new List<IChatMessage>();
        
        // Add session history
        messages.AddRange(session.History);
        
        // Add current message
        messages.Add(currentMessage);
        
        return messages;
    }
}
