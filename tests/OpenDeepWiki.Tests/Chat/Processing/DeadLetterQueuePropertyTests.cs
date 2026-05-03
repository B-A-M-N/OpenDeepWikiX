using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Queue;
using OpenDeepWiki.Tests.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Processing;

/// <summary>
/// Property-based tests for dead letter queue processing.
/// Feature: multi-platform-agent-chat, Property 15: Dead-letter queue processing
/// Validates: Requirements 10.4
/// </summary>
public class DeadLetterQueuePropertyTests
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
    /// Create for testing DatabaseMessageQueue（Maximum retries is2）
    /// </summary>
    private static DatabaseMessageQueue CreateMessageQueue(TestDbContext context, int maxRetryCount = 2)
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
    /// Property 15: Dead-letter queue processing
    /// For any Messages that failed processing and exceeded the maximum number of retries，should be moved to dead letter queue。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property FailedMessage_ExceedingMaxRetries_ShouldMoveToDeadLetter()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Test failure reason";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 2);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue
                var dequeued = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued);

                // First failure（Retry count becomes1）
                queue.FailAsync(dequeued.Id, reason).Wait();
                
                // Verify not yet entered dead letter queue
                var deadLetterCount1 = queue.GetDeadLetterCountAsync().Result;
                
                // Re-enqueue（Simulate retry）
                var entity1 = context.ChatMessageQueues.First();
                entity1.Status = "Pending";
                context.SaveChanges();
                
                // Dequeue again
                var dequeued2 = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued2);
                
                // Second failure（Retry count becomes2，Reach maximum value）
                queue.FailAsync(dequeued2.Id, reason).Wait();

                // Verify entered dead letter queue
                var deadLetterCount2 = queue.GetDeadLetterCountAsync().Result;
                var queueLength = queue.GetQueueLengthAsync().Result;

                return deadLetterCount1 == 0 && deadLetterCount2 == 1 && queueLength == 0;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Messages moved to dead-letter queue，Message no longer contained in the original queue。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DeadLetterMessage_ShouldNotBeInOriginalQueue()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Test failure reason";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 1);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue
                var dequeued = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued);

                // Failure（Directly enter dead-letter queue，Because maxRetryCount=1）
                queue.FailAsync(dequeued.Id, reason).Wait();

                // Verify original queue is empty
                var queueLength = queue.GetQueueLengthAsync().Result;
                
                // Verify dead letter queue has messages
                var deadLetterCount = queue.GetDeadLetterCountAsync().Result;

                // Try dequeuing again，should return null
                var nextDequeued = queue.DequeueAsync().Result;

                return queueLength == 0 && deadLetterCount == 1 && nextDequeued == null;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Messages in dead-letter queue，should retain original message content and error information。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DeadLetterMessage_ShouldPreserveContentAndError()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Specific error reason";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 1);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue and fail
                var dequeued = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued);
                queue.FailAsync(dequeued.Id, reason).Wait();

                // Get dead letter message
                var deadLetters = queue.GetDeadLetterMessagesAsync().Result;

                return deadLetters.Count == 1 &&
                       deadLetters[0].Message.Content == content &&
                       deadLetters[0].Message.Platform == platform &&
                       deadLetters[0].ErrorMessage == reason;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Messages in dead-letter queue，Can be re-processed。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DeadLetterMessage_CanBeReprocessed()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Test failure reason";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 1);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue and fail
                var dequeued = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued);
                queue.FailAsync(dequeued.Id, reason).Wait();

                // Verify in dead letter queue
                var deadLetterCountBefore = queue.GetDeadLetterCountAsync().Result;

                // Reprocess
                var reprocessed = queue.ReprocessDeadLetterAsync(dequeued.Id).Result;

                // Verify removed from dead letter queue
                var deadLetterCountAfter = queue.GetDeadLetterCountAsync().Result;
                var queueLength = queue.GetQueueLengthAsync().Result;

                return reprocessed &&
                       deadLetterCountBefore == 1 &&
                       deadLetterCountAfter == 0 &&
                       queueLength == 1;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Messages in dead-letter queue，Can be deleted。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DeadLetterMessage_CanBeDeleted()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Test failure reason";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 1);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue and fail
                var dequeued = queue.DequeueAsync().Result;
                Assert.NotNull(dequeued);
                queue.FailAsync(dequeued.Id, reason).Wait();

                // Verify in dead letter queue
                var deadLetterCountBefore = queue.GetDeadLetterCountAsync().Result;

                // Delete
                var deleted = queue.DeleteDeadLetterAsync(dequeued.Id).Result;

                // Verify deleted
                var deadLetterCountAfter = queue.GetDeadLetterCountAsync().Result;

                return deleted &&
                       deadLetterCountBefore == 1 &&
                       deadLetterCountAfter == 0;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Multiple dead-letter messages，Clear operation should delete all messages。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 50)]
    public Property ClearDeadLetterQueue_ShouldRemoveAllMessages()
    {
        return Prop.ForAll(
            Gen.Choose(2, 5).ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context, maxRetryCount: 1);

                // Create multiple messages and move them to dead-letter queue
                for (var i = 0; i < count; i++)
                {
                    var message = CreateQueuedMessage($"Message_{i}", platform, userId);
                    queue.EnqueueAsync(message).Wait();
                    var dequeued = queue.DequeueAsync().Result;
                    Assert.NotNull(dequeued);
                    queue.FailAsync(dequeued.Id, "Test failure").Wait();
                }

                // Verify dead letter queue has messages
                var deadLetterCountBefore = queue.GetDeadLetterCountAsync().Result;

                // Empty / Clear
                var clearedCount = queue.ClearDeadLetterQueueAsync().Result;

                // Verify cleared
                var deadLetterCountAfter = queue.GetDeadLetterCountAsync().Result;

                return deadLetterCountBefore == count &&
                       clearedCount == count &&
                       deadLetterCountAfter == 0;
            });
    }

    /// <summary>
    /// Property 15: Dead-letter queue processing
    /// For any Use MoveToDeadLetter Directly moved message，should immediately enter dead letter queue。
    /// Validates: Requirements 10.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MoveToDeadLetter_ShouldImmediatelyMoveMessage()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                var reason = "Manual move to dead letter";
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Directly move to dead-letter queue
                queue.MoveToDeadLetterAsync(message.Id, reason).Wait();

                // Verification
                var deadLetterCount = queue.GetDeadLetterCountAsync().Result;
                var queueLength = queue.GetQueueLengthAsync().Result;

                return deadLetterCount == 1 && queueLength == 0;
            });
    }

    /// <summary>
    /// Clearing an empty dead-letter queue should return0
    /// </summary>
    [Fact]
    public async Task ClearEmptyDeadLetterQueue_ShouldReturnZero()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);

        var clearedCount = await queue.ClearDeadLetterQueueAsync();

        Assert.Equal(0, clearedCount);
    }

    /// <summary>
    /// Reprocessing non-existent messages should return false
    /// </summary>
    [Fact]
    public async Task ReprocessNonExistentMessage_ShouldReturnFalse()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);

        var result = await queue.ReprocessDeadLetterAsync(Guid.NewGuid().ToString());

        Assert.False(result);
    }

    /// <summary>
    /// Deleting non-existent message should return false
    /// </summary>
    [Fact]
    public async Task DeleteNonExistentMessage_ShouldReturnFalse()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);

        var result = await queue.DeleteDeadLetterAsync(Guid.NewGuid().ToString());

        Assert.False(result);
    }
}
