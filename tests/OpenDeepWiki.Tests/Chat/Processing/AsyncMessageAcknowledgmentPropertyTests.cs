using System.Diagnostics;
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
/// Property-based tests for async message acknowledgment.
/// Feature: multi-platform-agent-chat, Property 14: Asynchronous Message Acknowledgment
/// Validates: Requirements 10.1
/// </summary>
public class AsyncMessageAcknowledgmentPropertyTests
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
            QueuedMessageType.Incoming
        );
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Platform messages received，System should return confirmation immediately after enqueuing the message，Enqueue operation should not block。
    /// Validates: Requirements 10.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property EnqueueAsync_ShouldCompleteQuickly()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                var message = CreateQueuedMessage(content, platform, userId);

                var stopwatch = Stopwatch.StartNew();
                queue.EnqueueAsync(message).Wait();
                stopwatch.Stop();

                // Enqueue operation should be at 100ms Completed within（Non-blocking）
                return stopwatch.ElapsedMilliseconds < 100;
            });
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Enqueued message，Should be immediately searchable after enqueuing。
    /// Validates: Requirements 10.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property EnqueueAsync_MessageShouldBeImmediatelyQueryable()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                var message = CreateQueuedMessage(content, platform, userId);

                // Queue length before enqueuing
                var lengthBefore = queue.GetQueueLengthAsync().Result;

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Queue length should increase immediately after enqueuing
                var lengthAfter = queue.GetQueueLengthAsync().Result;

                return lengthAfter == lengthBefore + 1;
            });
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Multiple messages enqueued concurrently，All enqueue operations should complete successfully。
    /// Validates: Requirements 10.1
    /// </summary>
    [Property(MaxTest = 50)]
    public Property EnqueueAsync_ConcurrentEnqueuesShouldAllSucceed()
    {
        return Prop.ForAll(
            Gen.Choose(2, 10).ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (count, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);

                // Create multiple messages
                var messages = Enumerable.Range(0, count)
                    .Select(i => CreateQueuedMessage($"Message_{i}", platform, userId))
                    .ToList();

                // Concurrent Enqueue
                var tasks = messages.Select(m => queue.EnqueueAsync(m)).ToArray();
                Task.WaitAll(tasks);

                // Verify all messages are enqueued
                var queueLength = queue.GetQueueLengthAsync().Result;
                return queueLength == count;
            });
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Enqueued message，Message content should remain complete。
    /// Validates: Requirements 10.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property EnqueueAsync_MessageContentShouldBePreserved()
    {
        return Prop.ForAll(
            GenerateValidContent().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            (content, platform, userId) =>
            {
                using var context = TestDbContext.Create();
                var queue = CreateMessageQueue(context);
                var message = CreateQueuedMessage(content, platform, userId);

                // Enqueue
                queue.EnqueueAsync(message).Wait();

                // Dequeue and verify content
                var dequeued = queue.DequeueAsync().Result;

                return dequeued != null &&
                       dequeued.Message.Content == content &&
                       dequeued.Message.Platform == platform &&
                       dequeued.Message.SenderId == userId;
            });
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Enqueued message，Enqueue operation should be non-blocking（Do not wait for processing to complete）。
    /// Validates: Requirements 10.1
    /// </summary>
    [Fact]
    public async Task EnqueueAsync_ShouldBeNonBlocking()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);

        // Enqueue multiple messages
        var tasks = new List<Task>();
        for (var i = 0; i < 10; i++)
        {
            var message = CreateQueuedMessage($"Message_{i}", "feishu", "user123");
            tasks.Add(queue.EnqueueAsync(message));
        }

        var stopwatch = Stopwatch.StartNew();
        await Task.WhenAll(tasks);
        stopwatch.Stop();

        // All enqueue operations should be in 500ms Completed within
        Assert.True(stopwatch.ElapsedMilliseconds < 500);

        // Verify all messages are enqueued
        var queueLength = await queue.GetQueueLengthAsync();
        Assert.Equal(10, queueLength);
    }

    /// <summary>
    /// Property 14: Asynchronous Message Acknowledgment
    /// For any Enqueued message，Status should be Pending。
    /// Validates: Requirements 10.1
    /// </summary>
    [Fact]
    public async Task EnqueueAsync_MessageStatusShouldBePending()
    {
        using var context = TestDbContext.Create();
        var queue = CreateMessageQueue(context);
        var message = CreateQueuedMessage("Test", "feishu", "user123");

        await queue.EnqueueAsync(message);

        // Directly query database to verify status
        var entity = context.ChatMessageQueues.FirstOrDefault();
        Assert.NotNull(entity);
        Assert.Equal("Pending", entity.Status);
    }
}
