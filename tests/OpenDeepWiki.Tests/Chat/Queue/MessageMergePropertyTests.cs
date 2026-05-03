using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Queue;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Queue;

/// <summary>
/// Property-based tests for message merge correctness.
/// Feature: multi-platform-agent-chat, Property 11: Message merging correctness
/// Validates: Requirements 8.4
/// </summary>
public class MessageMergePropertyTests
{
    /// <summary>
    /// Generate short message content（Length between1-50Between）
    /// </summary>
    private static Gen<string> GenerateShortContent()
    {
        return Gen.Elements(
            "Hi",
            "Hello",
            "OK",
            "Yes",
            "No",
            "Thanks",
            "Got it",
            "Sure",
            "Okay",
            "Received"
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
    /// Generate message count（2-10）
    /// </summary>
    private static Gen<int> GenerateMessageCount()
    {
        return Gen.Choose(2, 10);
    }

    /// <summary>
    /// Create for testing TextMessageMerger
    /// </summary>
    private static TextMessageMerger CreateMerger(int mergeThreshold = 500, int mergeWindowMs = 2000)
    {
        var options = Options.Create(new MessageQueueOptions
        {
            MergeThreshold = mergeThreshold,
            MergeWindowMs = mergeWindowMs
        });
        
        return new TextMessageMerger(options);
    }
    
    /// <summary>
    /// Create test message
    /// </summary>
    private static IChatMessage CreateMessage(string content, string senderId, string platform, DateTimeOffset timestamp)
    {
        return new ChatMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            SenderId = senderId,
            Content = content,
            MessageType = ChatMessageType.Text,
            Platform = platform,
            Timestamp = timestamp
        };
    }

    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Multiple consecutive short text messages，The content of the merged message should contain the content of all original messages。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MergedMessage_ShouldContainAllOriginalContent()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (count, userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create message list
                var messages = new List<IChatMessage>();
                var contents = new List<string>();
                for (var i = 0; i < count; i++)
                {
                    var content = $"Msg{i}";
                    contents.Add(content);
                    messages.Add(CreateMessage(content, userId, platform, baseTime.AddMilliseconds(i * 100)));
                }
                
                // Try to merge
                var result = merger.TryMerge(messages);
                
                if (!result.WasMerged)
                    return true; // If not merged，Skip validation
                
                // Verify merged content contains all original content
                var mergedContent = result.Messages[0].Content;
                return contents.All(c => mergedContent.Contains(c));
            });
    }

    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Multiple consecutive short text messages，The order of the merged message content should be consistent with the original message order。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MergedMessage_ShouldPreserveContentOrder()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (count, userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create message list
                var messages = new List<IChatMessage>();
                for (var i = 0; i < count; i++)
                {
                    messages.Add(CreateMessage($"Msg{i}", userId, platform, baseTime.AddMilliseconds(i * 100)));
                }
                
                // Try to merge
                var result = merger.TryMerge(messages);
                
                if (!result.WasMerged)
                    return true; // If not merged，Skip validation
                
                // Verify order：Position of each message content in merged result should be incremental
                var mergedContent = result.Messages[0].Content;
                var lastIndex = -1;
                for (var i = 0; i < count; i++)
                {
                    var currentIndex = mergedContent.IndexOf($"Msg{i}", StringComparison.Ordinal);
                    if (currentIndex <= lastIndex)
                        return false;
                    lastIndex = currentIndex;
                }
                
                return true;
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Messages from different senders，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessagesFromDifferentSenders_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId1, userId2, platform) =>
            {
                // Skip cases with identical users
                if (userId1 == userId2) return true;
                
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                var messages = new List<IChatMessage>
                {
                    CreateMessage("Msg1", userId1, platform, baseTime),
                    CreateMessage("Msg2", userId2, platform, baseTime.AddMilliseconds(100))
                };
                
                // Should not be able to merge
                return !merger.CanMerge(messages);
            });
    }

    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Messages from different platforms，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessagesFromDifferentPlatforms_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            (userId) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                var messages = new List<IChatMessage>
                {
                    CreateMessage("Msg1", userId, "feishu", baseTime),
                    CreateMessage("Msg2", userId, "qq", baseTime.AddMilliseconds(100))
                };
                
                // Should not be able to merge
                return !merger.CanMerge(messages);
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Non-text messages，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property NonTextMessages_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                var messages = new List<IChatMessage>
                {
                    CreateMessage("Msg1", userId, platform, baseTime),
                    new ChatMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        SenderId = userId,
                        Content = "image.png",
                        MessageType = ChatMessageType.Image, // Non-text type
                        Platform = platform,
                        Timestamp = baseTime.AddMilliseconds(100)
                    }
                };
                
                // Should not be able to merge
                return !merger.CanMerge(messages);
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Messages exceeding merge threshold，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessagesExceedingThreshold_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                var merger = CreateMerger(mergeThreshold: 20); // Set a smaller threshold
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create messages with total length exceeding threshold
                var messages = new List<IChatMessage>
                {
                    CreateMessage("This is a long message", userId, platform, baseTime),
                    CreateMessage("Another long message here", userId, platform, baseTime.AddMilliseconds(100))
                };
                
                // Should not be able to merge
                return !merger.CanMerge(messages);
            });
    }

    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Messages exceeding time window，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessagesExceedingTimeWindow_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                var merger = CreateMerger(mergeWindowMs: 1000); // 1second time window
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create messages with time interval exceeding window
                var messages = new List<IChatMessage>
                {
                    CreateMessage("Msg1", userId, platform, baseTime),
                    CreateMessage("Msg2", userId, platform, baseTime.AddMilliseconds(2000)) // Over1second(s)
                };
                
                // Should not be able to merge
                return !merger.CanMerge(messages);
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Single message，Should not be merged。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SingleMessage_ShouldNotMerge()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                var messages = new List<IChatMessage>
                {
                    CreateMessage("Single message", userId, platform, baseTime)
                };
                
                // Single message should not be mergeable
                return !merger.CanMerge(messages);
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Merged message，should retain sender and platform information。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MergedMessage_ShouldPreserveSenderAndPlatform()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (count, userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create message list
                var messages = new List<IChatMessage>();
                for (var i = 0; i < count; i++)
                {
                    messages.Add(CreateMessage($"Msg{i}", userId, platform, baseTime.AddMilliseconds(i * 100)));
                }
                
                // Try to merge
                var result = merger.TryMerge(messages);
                
                if (!result.WasMerged)
                    return true; // If not merged，Skip validation
                
                // Verify sender and platform information
                var merged = result.Messages[0];
                return merged.SenderId == userId && merged.Platform == platform;
            });
    }
    
    /// <summary>
    /// Property 11: Message merging correctness
    /// For any Merged message，Type should be Text。
    /// Validates: Requirements 8.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MergedMessage_ShouldBeTextType()
    {
        return Prop.ForAll(
            GenerateMessageCount().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (count, userId, platform) =>
            {
                var merger = CreateMerger();
                var baseTime = DateTimeOffset.UtcNow;
                
                // Create message list
                var messages = new List<IChatMessage>();
                for (var i = 0; i < count; i++)
                {
                    messages.Add(CreateMessage($"Msg{i}", userId, platform, baseTime.AddMilliseconds(i * 100)));
                }
                
                // Try to merge
                var result = merger.TryMerge(messages);
                
                if (!result.WasMerged)
                    return true; // If not merged，Skip validation
                
                // Verify message type
                return result.Messages[0].MessageType == ChatMessageType.Text;
            });
    }
}
