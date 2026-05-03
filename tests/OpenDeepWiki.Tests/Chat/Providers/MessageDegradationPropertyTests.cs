using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Providers;

namespace OpenDeepWiki.Tests.Chat.Providers;

/// <summary>
/// Property-based tests for message type degradation.
/// Feature: multi-platform-agent-chat, Property 3: Message type fallback correctness
/// Validates: Requirements 1.5
/// </summary>
public class MessageDegradationPropertyTests
{
    private readonly TestMessageProvider _provider;
    
    public MessageDegradationPropertyTests()
    {
        var logger = LoggerFactory.Create(builder => builder.AddConsole())
            .CreateLogger<TestMessageProvider>();
        var options = Options.Create(new ProviderOptions());
        
        // Create only supporting Text Type of / Types Provider
        _provider = new TestMessageProvider(logger, options, new HashSet<ChatMessageType> { ChatMessageType.Text });
    }
    
    /// <summary>
    /// Generate non-text message types
    /// </summary>
    private static Gen<ChatMessageType> GenerateNonTextMessageType()
    {
        return Gen.Elements(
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
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello, world!",
            "This is a test message",
            "Test message with special chars: @#$%",
            "Multi\nline\nmessage",
            "Short",
            "A longer message that contains more text to test the degradation behavior"
        );
    }
    
    /// <summary>
    /// Generate valid ChatMessage
    /// </summary>
    private static Gen<ChatMessage> GenerateChatMessage(ChatMessageType messageType)
    {
        return GenerateValidContent().Select(content => new ChatMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            SenderId = "user123",
            ReceiverId = "bot456",
            Content = content,
            MessageType = messageType,
            Platform = "test",
            Timestamp = DateTimeOffset.UtcNow,
            Metadata = new Dictionary<string, object> { { "key", "value" } }
        });
    }
    
    /// <summary>
    /// Property 3: Message type fallback correctness
    /// For any Message type not supported by the target platform，Downgraded message type must be Text。
    /// Validates: Requirements 1.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DegradedMessage_ShouldHaveTextType()
    {
        return Prop.ForAll(
            GenerateNonTextMessageType().SelectMany(GenerateChatMessage).ToArbitrary(),
            message =>
            {
                var degraded = _provider.TestDegradeMessage(message);
                return degraded.MessageType == ChatMessageType.Text;
            });
    }
    
    /// <summary>
    /// Property 3: Message type fallback correctness
    /// For any Message type not supported by the target platform，Original content information should be preserved in the downgraded Content In/Medium。
    /// Validates: Requirements 1.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DegradedMessage_ShouldPreserveOriginalContent()
    {
        return Prop.ForAll(
            GenerateNonTextMessageType().SelectMany(GenerateChatMessage).ToArbitrary(),
            message =>
            {
                var degraded = _provider.TestDegradeMessage(message);
                // Downgraded content should include original content
                return degraded.Content.Contains(message.Content);
            });
    }
    
    /// <summary>
    /// Property 3: Message type fallback correctness
    /// For any Message type not supported by the target platform，Downgraded Content should include original message type identifier。
    /// Validates: Requirements 1.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DegradedMessage_ShouldContainOriginalTypeIndicator()
    {
        return Prop.ForAll(
            GenerateNonTextMessageType().SelectMany(GenerateChatMessage).ToArbitrary(),
            message =>
            {
                var degraded = _provider.TestDegradeMessage(message);
                // Downgraded content should include original type identifier
                var typeIndicator = $"[{message.MessageType}]";
                return degraded.Content.Contains(typeIndicator);
            });
    }
    
    /// <summary>
    /// Property 3: Message type fallback correctness
    /// For any Text type message，Downgrade processing should not be performed。
    /// Validates: Requirements 1.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property TextMessage_ShouldNotBeModified()
    {
        return Prop.ForAll(
            GenerateChatMessage(ChatMessageType.Text).ToArbitrary(),
            message =>
            {
                var result = _provider.TestDegradeMessage(message);
                // Text message should remain unchanged
                return result.MessageId == message.MessageId &&
                       result.Content == message.Content &&
                       result.MessageType == ChatMessageType.Text;
            });
    }
    
    /// <summary>
    /// Property 3: Message type fallback correctness
    /// For any Downgraded message，Key Fields（MessageId、SenderId、Platform、Timestamp）should remain unchanged。
    /// Validates: Requirements 1.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DegradedMessage_ShouldPreserveKeyFields()
    {
        return Prop.ForAll(
            GenerateNonTextMessageType().SelectMany(GenerateChatMessage).ToArbitrary(),
            message =>
            {
                var degraded = _provider.TestDegradeMessage(message);
                return degraded.MessageId == message.MessageId &&
                       degraded.SenderId == message.SenderId &&
                       degraded.ReceiverId == message.ReceiverId &&
                       degraded.Platform == message.Platform &&
                       degraded.Timestamp == message.Timestamp;
            });
    }
}
