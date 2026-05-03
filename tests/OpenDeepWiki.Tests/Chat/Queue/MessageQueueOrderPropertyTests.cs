using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Queue;
using OpenDeepWiki.Tests.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Queue;

/// <summary>
/// Property-based tests for message queue order preservation.
/// Feature: multi-platform-agent-chat, Property 9: Message queue order preservation
/// Validates: Requirements 8.1
/// </summary>
public class MessageQueueOrderPropertyTests
{
    /// <summary>
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello",
            "Test message",
            "Hello World",
            "Message content 123",
            "Short"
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
        return Gen.Elements("feishu", "qq", "wechat");
    }
    
    /// <summary>
    /// Generate message count（1-20）
    /// </summary>
    private static Gen<int> GenerateMessageCount()
    {
        return Gen.Choose(1, 20);
    }

    /// <summary>
    /// Create for testing DatabaseMessageQueue
    /// </summary>
    private static DatabaseMessageQueue CreateMessageQueue(TestDbContext context)
    {
        var logger = new LoggerFactory().CreateLogger<DatabaseMessageQueue>();
        var options = Options.Create(new MessageQueueOptions
        {
            MaxRetryCount = 3,
            DefaultRetryDelaySeconds = 30,
            MessageIntervalMs = 500
        });
        
        return new DatabaseMessageQueue(context, logger, options);
    }
    
    /// <summary>
    /// Create test message
    /// </summary>
    private static QueuedMessage CreateQueuedMessage(string content, string platform, string userId)
    {
        var message = new ChatMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            SenderId = userId,
            Content = content,
            MessageType = ChatMessageType.Text,
            Platform = platform,
            Timestamp = DateTimeOffset.UtcNow
        };
        
        return new QueuedMessage(
            Guid.NewGuid().ToString(),
            message,
            Guid.NewGuid().ToString(),
            userId,
            QueuedMessageType.Outgoing
        );
    }

    /// <summary>
    /// Property 9: Message queue order preservation
    /// For any Sequence of messages queued in order，Dequeue order should match enqueue order（FIFO）。
    /// Validates: Requirements 8.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessageQueue_ShouldMaintainFIFOOrder()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                
                // Generate and enqueue message
                var enqueuedContents = new List<string>();
                for (var i = 0; i < count; i++)
                {
                    var content = $"Message_{i}";
                    enqueuedContents.Add(content);
                    var message = CreateQueuedMessage(content, platform, userId);
                    queue.EnqueueAsync(message).Wait();
                    // Add a small delay to ensure different timestamps
                    Thread.Sleep(1);
                }
                
                // Dequeue and verify order
                var dequeuedContents = new List<string>();
                while (queue.GetQueueLengthAsync().Result > 0)
                {
                    var item = queue.DequeueAsync().Result;
                    if (item != null)
                    {
                        dequeuedContents.Add(item.Message.Content);
                        queue.CompleteAsync(item.Id).Wait();
                    }
                }
                
                return enqueuedContents.SequenceEqual(dequeuedContents);
            });
    }

    /// <summary>
    /// Property 9: Message queue order preservation
    /// For any Enqueued message，Queue length should correctly reflect the number of pending messages。
    /// Validates: Requirements 8.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessageQueue_LengthShouldReflectPendingMessages()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                
                // Enqueue message
                for (var i = 0; i < count; i++)
                {
                    var message = CreateQueuedMessage($"Message_{i}", platform, userId);
                    queue.EnqueueAsync(message).Wait();
                }
                
                // Verify queue length
                var length = queue.GetQueueLengthAsync().Result;
                return length == count;
            });
    }
    
    /// <summary>
    /// Property 9: Message queue order preservation
    /// For any Completed message，Should not be dequeued again。
    /// Validates: Requirements 8.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessageQueue_CompletedMessagesShouldNotDequeue()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                
                // Enqueue message
                var messageIds = new List<string>();
                for (var i = 0; i < count; i++)
                {
                    var message = CreateQueuedMessage($"Message_{i}", platform, userId);
                    queue.EnqueueAsync(message).Wait();
                    messageIds.Add(message.Id);
                }
                
                // Dequeue and complete all messages
                var dequeuedIds = new HashSet<string>();
                while (queue.GetQueueLengthAsync().Result > 0)
                {
                    var item = queue.DequeueAsync().Result;
                    if (item != null)
                    {
                        dequeuedIds.Add(item.Id);
                        queue.CompleteAsync(item.Id).Wait();
                    }
                }
                
                // Try dequeuing again，should return null
                var extraItem = queue.DequeueAsync().Result;
                
                return extraItem == null && dequeuedIds.Count == count;
            });
    }
    
    /// <summary>
    /// Property 9: Message queue order preservation
    /// For any Empty queue，Dequeue should return null。
    /// Validates: Requirements 8.1
    /// </summary>
    [Fact]
    public async Task EmptyQueue_DequeueShouldReturnNull()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);
        
        var result = await queue.DequeueAsync();
        
        Assert.Null(result);
    }
    
    /// <summary>
    /// Property 9: Message queue order preservation
    /// For any Empty queue，Length should be 0。
    /// Validates: Requirements 8.1
    /// </summary>
    [Fact]
    public async Task EmptyQueue_LengthShouldBeZero()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);
        
        var length = await queue.GetQueueLengthAsync();
        
        Assert.Equal(0, length);
    }
}
