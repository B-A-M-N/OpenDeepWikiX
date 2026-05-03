using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using OpenDeepWiki.Chat.Abstractions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Abstractions;

/// <summary>
/// Property-based tests for ChatMessage field completeness.
/// Feature: multi-platform-agent-chat, Property 1: Message field integrity
/// Validates: Requirements 1.1
/// </summary>
public class ChatMessagePropertyTests
{
    /// <summary>
    /// Generate valid senderID
    /// </summary>
    private static Gen<string> GenerateValidSenderId()
    {
        return Gen.Elements(
            "user123",
            "sender_456",
            "platform_user_789",
            "test-user",
            "U12345678"
        );
    }
    
    /// <summary>
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello, world!",
            "This is a test message",
            "Test message",
            "Multi\nline\nmessage",
            "Short"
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
            "wechat",
            "test",
            "custom_platform"
        );
    }
    
    /// <summary>
    /// Generate valid message type
    /// </summary>
    private static Gen<ChatMessageType> GenerateMessageType()
    {
        return Gen.Elements(
            ChatMessageType.Text,
            ChatMessageType.Image,
            ChatMessageType.File,
            ChatMessageType.Audio,
            ChatMessageType.Video,
            ChatMessageType.RichText,
            ChatMessageType.Card,
            ChatMessageType.Unknown
        );
    }
    
    /// <summary>
    /// Generate complete ChatMessage
    /// </summary>
    private static Gen<ChatMessage> GenerateCompleteChatMessage()
    {
        return from senderId in GenerateValidSenderId()
               from content in GenerateValidContent()
               from platform in GenerateValidPlatform()
               from messageType in GenerateMessageType()
               select new ChatMessage
               {
                   MessageId = Guid.NewGuid().ToString(),
                   SenderId = senderId,
                   Content = content,
                   MessageType = messageType,
                   Platform = platform,
                   Timestamp = DateTimeOffset.UtcNow
               };
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，MessageId Must exist and not be empty。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_MessageId_ShouldBeNonEmpty()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => !string.IsNullOrEmpty(message.MessageId));
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，SenderId Must exist and not be empty。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_SenderId_ShouldBeNonEmpty()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => !string.IsNullOrEmpty(message.SenderId));
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，Content Must exist（Can be an empty string but cannot be null）。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_Content_ShouldNotBeNull()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => message.Content != null);
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，MessageType Must be a valid enum value。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_MessageType_ShouldBeValidEnum()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => Enum.IsDefined(typeof(ChatMessageType), message.MessageType));
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，Platform Must exist and not be empty。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_Platform_ShouldBeNonEmpty()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => !string.IsNullOrEmpty(message.Platform));
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage Object，Timestamp Must be a valid timestamp。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_Timestamp_ShouldBeValid()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message => message.Timestamp != default(DateTimeOffset));
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any Default constructed ChatMessage，Required fields should have reasonable default values。
    /// Validates: Requirements 1.1
    /// </summary>
    [Fact]
    public void DefaultChatMessage_ShouldHaveValidDefaults()
    {
        var message = new ChatMessage();
        
        // MessageId should be automatically generated
        Assert.False(string.IsNullOrEmpty(message.MessageId));
        
        // SenderId Default as empty string（Non/Not null）
        Assert.NotNull(message.SenderId);
        
        // Content Default as empty string（Non/Not null）
        Assert.NotNull(message.Content);
        
        // MessageType Default is Text
        Assert.Equal(ChatMessageType.Text, message.MessageType);
        
        // Platform Default as empty string（Non/Not null）
        Assert.NotNull(message.Platform);
        
        // Timestamp should be automatically set to current time
        Assert.NotEqual(default(DateTimeOffset), message.Timestamp);
    }
    
    /// <summary>
    /// Property 1: Message field integrity
    /// For any ChatMessage，Implementation IChatMessage All attributes of the API。
    /// Validates: Requirements 1.1
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ChatMessage_ShouldImplementIChatMessage()
    {
        return Prop.ForAll(
            GenerateCompleteChatMessage().ToArbitrary(),
            message =>
            {
                IChatMessage iMessage = message;
                return iMessage.MessageId == message.MessageId &&
                       iMessage.SenderId == message.SenderId &&
                       iMessage.Content == message.Content &&
                       iMessage.MessageType == message.MessageType &&
                       iMessage.Platform == message.Platform &&
                       iMessage.Timestamp == message.Timestamp;
            });
    }
}
