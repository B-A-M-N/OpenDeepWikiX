using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Sessions;

/// <summary>
/// Property-based tests for session history limit.
/// Feature: multi-platform-agent-chat, Property 7: Session history limit
/// Validates: Requirements 6.3
/// </summary>
public class SessionHistoryLimitPropertyTests
{
    /// <summary>
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello, world!",
            "This is a test message",
            "Test message",
            "Short",
            "Another message"
        );
    }
    
    /// <summary>
    /// Generate valid senderID
    /// </summary>
    private static Gen<string> GenerateValidSenderId()
    {
        return Gen.Elements(
            "user123",
            "sender_456",
            "platform_user_789"
        );
    }
    
    /// <summary>
    /// Generate ChatMessage
    /// </summary>
    private static Gen<ChatMessage> GenerateChatMessage()
    {
        return from content in GenerateValidContent()
               from senderId in GenerateValidSenderId()
               select new ChatMessage
               {
                   MessageId = Guid.NewGuid().ToString(),
                   SenderId = senderId,
                   Content = content,
                   MessageType = ChatMessageType.Text,
                   Platform = "test",
                   Timestamp = DateTimeOffset.UtcNow
               };
    }
    
    /// <summary>
    /// Generate message list
    /// </summary>
    private static Gen<List<ChatMessage>> GenerateMessageList(int minCount, int maxCount)
    {
        return Gen.Choose(minCount, maxCount)
            .SelectMany(count => Gen.ListOf(GenerateChatMessage()).Select(l => l.Take(count).ToList()));
    }

    /// <summary>
    /// Property 7: Session history limit
    /// For any Configured maximum history message count N Session of，History count should not exceed limit after adding message N。
    /// Validates: Requirements 6.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionHistory_ShouldNotExceedMaxLimit()
    {
        return Prop.ForAll(
            Gen.Choose(5, 20).ToArbitrary(),  // maxHistoryCount
            Gen.Choose(1, 50).ToArbitrary(),  // messageCount to add
            (maxHistoryCount, messageCount) =>
            {
                var session = new ChatSessionImpl(
                    Guid.NewGuid().ToString(),
                    "user123",
                    "test")
                {
                    MaxHistoryCount = maxHistoryCount
                };
                
                // Add message
                for (int i = 0; i < messageCount; i++)
                {
                    var message = new ChatMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        SenderId = "user123",
                        Content = $"Message {i}",
                        MessageType = ChatMessageType.Text,
                        Platform = "test",
                        Timestamp = DateTimeOffset.UtcNow
                    };
                    session.AddMessage(message);
                }
                
                // Number of history records should not exceed the maximum limit
                return session.History.Count <= maxHistoryCount;
            });
    }
    
    /// <summary>
    /// Property 7: Session history limit
    /// For any Session，When the message count does not exceed the limit，All messages should be retained。
    /// Validates: Requirements 6.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionHistory_ShouldKeepAllMessages_WhenUnderLimit()
    {
        return Prop.ForAll(
            Gen.Choose(10, 50).ToArbitrary(),  // maxHistoryCount
            Gen.Choose(1, 9).ToArbitrary(),    // messageCount (less than min maxHistoryCount)
            (maxHistoryCount, messageCount) =>
            {
                var session = new ChatSessionImpl(
                    Guid.NewGuid().ToString(),
                    "user123",
                    "test")
                {
                    MaxHistoryCount = maxHistoryCount
                };
                
                // Add message
                for (int i = 0; i < messageCount; i++)
                {
                    var message = new ChatMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        SenderId = "user123",
                        Content = $"Message {i}",
                        MessageType = ChatMessageType.Text,
                        Platform = "test",
                        Timestamp = DateTimeOffset.UtcNow
                    };
                    session.AddMessage(message);
                }
                
                // When the message count does not exceed the limit，All messages should be retained
                return session.History.Count == messageCount;
            });
    }

    /// <summary>
    /// Property 7: Session history limit
    /// For any Session，When the limit is exceeded，should retain the latest message。
    /// Validates: Requirements 6.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionHistory_ShouldKeepNewestMessages_WhenOverLimit()
    {
        return Prop.ForAll(
            Gen.Choose(5, 15).ToArbitrary(),   // maxHistoryCount
            Gen.Choose(20, 40).ToArbitrary(),  // messageCount (more than maxHistoryCount)
            (maxHistoryCount, messageCount) =>
            {
                var session = new ChatSessionImpl(
                    Guid.NewGuid().ToString(),
                    "user123",
                    "test")
                {
                    MaxHistoryCount = maxHistoryCount
                };
                
                var messageIds = new List<string>();
                
                // Add message
                for (int i = 0; i < messageCount; i++)
                {
                    var messageId = Guid.NewGuid().ToString();
                    messageIds.Add(messageId);
                    
                    var message = new ChatMessage
                    {
                        MessageId = messageId,
                        SenderId = "user123",
                        Content = $"Message {i}",
                        MessageType = ChatMessageType.Text,
                        Platform = "test",
                        Timestamp = DateTimeOffset.UtcNow
                    };
                    session.AddMessage(message);
                }
                
                // should retain the latest message
                var expectedMessageIds = messageIds.Skip(messageCount - maxHistoryCount).ToList();
                var actualMessageIds = session.History.Select(m => m.MessageId).ToList();
                
                return expectedMessageIds.SequenceEqual(actualMessageIds);
            });
    }
    
    /// <summary>
    /// Property 7: Session history limit
    /// For any Session，History should be empty after clearing history。
    /// Validates: Requirements 6.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionHistory_ShouldBeEmpty_AfterClear()
    {
        return Prop.ForAll(
            Gen.Choose(1, 20).ToArbitrary(),  // messageCount
            messageCount =>
            {
                var session = new ChatSessionImpl(
                    Guid.NewGuid().ToString(),
                    "user123",
                    "test");
                
                // Add message
                for (int i = 0; i < messageCount; i++)
                {
                    var message = new ChatMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        SenderId = "user123",
                        Content = $"Message {i}",
                        MessageType = ChatMessageType.Text,
                        Platform = "test",
                        Timestamp = DateTimeOffset.UtcNow
                    };
                    session.AddMessage(message);
                }
                
                // Clear history
                session.ClearHistory();
                
                // History records should be empty
                return session.History.Count == 0;
            });
    }
    
    /// <summary>
    /// Property 7: Session history limit
    /// For any Session，Last activity time should be updated after adding message。
    /// Validates: Requirements 6.3
    /// </summary>
    [Fact]
    public void SessionHistory_AddMessage_ShouldUpdateLastActivityAt()
    {
        var session = new ChatSessionImpl(
            Guid.NewGuid().ToString(),
            "user123",
            "test");
        
        var initialLastActivityAt = session.LastActivityAt;
        
        // Wait for a short while
        Thread.Sleep(10);
        
        var message = new ChatMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            SenderId = "user123",
            Content = "Test message",
            MessageType = ChatMessageType.Text,
            Platform = "test",
            Timestamp = DateTimeOffset.UtcNow
        };
        session.AddMessage(message);
        
        // Last active time should be updated
        Assert.True(session.LastActivityAt > initialLastActivityAt);
    }
}
