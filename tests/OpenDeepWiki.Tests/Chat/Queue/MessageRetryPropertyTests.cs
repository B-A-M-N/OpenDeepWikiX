using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Queue;
using OpenDeepWiki.Tests.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Queue;

/// <summary>
/// Property-based tests for message retry mechanism.
/// Feature: multi-platform-agent-chat, Property 10: Message retry mechanism
/// Validates: Requirements 7.4, 8.5
/// </summary>
public class MessageRetryPropertyTests
{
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
    /// Generation retry count（1-5）
    /// </summary>
    private static Gen<int> GenerateRetryCount()
    {
        return Gen.Choose(1, 5);
    }
    
    /// <summary>
    /// Generation delay seconds（1-60）
    /// </summary>
    private static Gen<int> GenerateDelaySeconds()
    {
        return Gen.Choose(1, 60);
    }

    /// <summary>
    /// Create for testing DatabaseMessageQueue
    /// </summary>
    private static DatabaseMessageQueue CreateMessageQueue(TestDbContext context, int maxRetryCount = 3)
    {
        var logger = new LoggerFactory().CreateLogger<DatabaseMessageQueue>();
        var options = Options.Create(new MessageQueueOptions
        {
            MaxRetryCount = maxRetryCount,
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
    /// Property 10: Message retry mechanism
    /// For any Failed to send message，Call RetryAsync After / Backend RetryCount should increment。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property RetryAsync_ShouldIncrementRetryCount()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateDelaySeconds().ToArbitrary(),
            (platform, userId, delaySeconds) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                
                // Enqueue message
                var message = CreateQueuedMessage("Test message", platform, userId);
                queue.EnqueueAsync(message).Wait();
                
                // Dequeue message
                var dequeued = queue.DequeueAsync().Result;
                if (dequeued == null) return false;
                
                // Get initial retry count
                var entityBefore = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                var initialRetryCount = entityBefore?.RetryCount ?? 0;
                
                // Call retry
                queue.RetryAsync(dequeued.Id, delaySeconds).Wait();
                
                // Verify retry count increment
                context.Entry(entityBefore!).Reload();
                var entityAfter = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                
                return entityAfter != null && entityAfter.RetryCount == initialRetryCount + 1;
            });
    }

    /// <summary>
    /// Property 10: Message retry mechanism
    /// For any Retried message，Status should change to Pending And type should become Retry。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property RetryAsync_ShouldSetStatusToPendingAndTypeToRetry()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 5); // Set a higher number of retries
                
                // Enqueue message
                var message = CreateQueuedMessage("Test message", platform, userId);
                queue.EnqueueAsync(message).Wait();
                
                // Dequeue message
                var dequeued = queue.DequeueAsync().Result;
                if (dequeued == null) return false;
                
                // Call retry
                queue.RetryAsync(dequeued.Id, 30).Wait();
                
                // Verify state and type
                var entity = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                
                return entity != null && 
                       entity.Status == "Pending" && 
                       entity.QueueType == "Retry";
            });
    }
    
    /// <summary>
    /// Property 10: Message retry mechanism
    /// For any Messages exceeding maximum retry count，should be moved to dead letter queue。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property RetryAsync_ExceedingMaxRetry_ShouldMoveToDeadLetter()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (platform, userId) =>
            {
                using var context = TestDbContext.Create();
                const int maxRetryCount = 3;
                var queue = CreateMessageQueue(context, maxRetryCount);
                
                // Enqueue message
                var message = CreateQueuedMessage("Test message", platform, userId);
                queue.EnqueueAsync(message).Wait();
                
                // Dequeue message
                var dequeued = queue.DequeueAsync().Result;
                if (dequeued == null) return false;
                
                // Retry until maximum count is exceeded
                for (var i = 0; i < maxRetryCount; i++)
                {
                    queue.RetryAsync(dequeued.Id, 0).Wait();
                }
                
                // Verify message moved to dead letter queue
                var entity = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                
                return entity != null && entity.Status == "DeadLetter";
            });
    }

    /// <summary>
    /// Property 10: Message retry mechanism
    /// For any Call FailAsync Message of，RetryCount should increment。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property FailAsync_ShouldIncrementRetryCount()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                
                // Enqueue message
                var message = CreateQueuedMessage("Test message", platform, userId);
                queue.EnqueueAsync(message).Wait();
                
                // Dequeue message
                var dequeued = queue.DequeueAsync().Result;
                if (dequeued == null) return false;
                
                // Get initial retry count
                var entityBefore = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                var initialRetryCount = entityBefore?.RetryCount ?? 0;
                
                // Call failed
                queue.FailAsync(dequeued.Id, "Test failure").Wait();
                
                // Verify retry count increment
                context.Entry(entityBefore!).Reload();
                var entityAfter = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                
                return entityAfter != null && entityAfter.RetryCount == initialRetryCount + 1;
            });
    }
    
    /// <summary>
    /// Property 10: Message retry mechanism
    /// For any Call FailAsync Messages exceeding maximum retry count，should be moved to dead letter queue。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property FailAsync_ExceedingMaxRetry_ShouldMoveToDeadLetter()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (platform, userId) =>
            {
                using var context = TestDbContext.Create();
                const int maxRetryCount = 3;
                var queue = CreateMessageQueue(context, maxRetryCount);
                
                // Enqueue message
                var message = CreateQueuedMessage("Test message", platform, userId);
                queue.EnqueueAsync(message).Wait();
                
                // Dequeue message
                var dequeued = queue.DequeueAsync().Result;
                if (dequeued == null) return false;
                
                // Failed until maximum attempts exceeded
                for (var i = 0; i < maxRetryCount; i++)
                {
                    queue.FailAsync(dequeued.Id, $"Failure {i + 1}").Wait();
                }
                
                // Verify message moved to dead letter queue
                var entity = context.ChatMessageQueues.Find(Guid.Parse(dequeued.Id));
                
                return entity != null && entity.Status == "DeadLetter";
            });
    }
    
    /// <summary>
    /// Property 10: Message retry mechanism
    /// For any Messages in dead-letter queue，GetDeadLetterCountAsync should count correctly。
    /// Validates: Requirements 7.4, 8.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DeadLetterCount_ShouldReflectDeadLetterMessages()
    {
        return Prop.ForAll(
            Gen.Choose(1, 5).ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                const int maxRetryCount = 1; // Set to1，So that the first failure will enter the dead letter queue
                var queue = CreateMessageQueue(context, maxRetryCount);
                
                // Enqueue and send message to dead letter queue
                for (var i = 0; i < count; i++)
                {
                    var message = CreateQueuedMessage($"Message_{i}", platform, userId);
                    queue.EnqueueAsync(message).Wait();
                    
                    var dequeued = queue.DequeueAsync().Result;
                    if (dequeued != null)
                    {
                        queue.FailAsync(dequeued.Id, "Test failure").Wait();
                    }
                }
                
                // Verify dead letter queue count
                var deadLetterCount = queue.GetDeadLetterCountAsync().Result;
                
                return deadLetterCount == count;
            });
    }
}
