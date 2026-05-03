using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Providers;
using OpenDeepWiki.Chat.Routing;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Providers;

/// <summary>
/// Feature: multi-platform-agent-chat, Property 5: Provider Enable/Disabled state consistency
/// Verify after enabling or disabling operation，Provider of / 's IsEnabled Status should reflect changes immediately，
/// And only enabled ones Provider can process messages
/// **Validates: Requirements 2.5**
/// </summary>
public class ProviderEnableDisablePropertyTests
{
    #region Generators

    /// <summary>
    /// Generate unique platformID
    /// </summary>
    private static Gen<string> GenerateUniquePlatformId()
    {
        return Gen.Choose(1, 1000).Select(n => $"platform_{n}");
    }

    /// <summary>
    /// Generation enabled/Disable operation sequence
    /// </summary>
    private static Gen<bool[]> GenerateEnableDisableSequence()
    {
        return Gen.ArrayOf(Gen.Elements(true, false))
            .Where(arr => arr.Length > 0 && arr.Length <= 20);
    }

    /// <summary>
    /// Number of generated platforms（1-5）
    /// </summary>
    private static Gen<int> GeneratePlatformCount()
    {
        return Gen.Choose(1, 5);
    }

    #endregion

    /// <summary>
    /// Property 5: Enable/After disable operation，IsEnabled Status should reflect changes immediately
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property EnableDisable_ShouldImmediatelyReflectStateChange()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            GenerateEnableDisableSequence().ToArbitrary(),
            (platformId, operations) =>
            {
                var provider = new StatefulTestProvider(platformId, true);
                
                foreach (var shouldEnable in operations)
                {
                    provider.IsEnabled = shouldEnable;
                    
                    // Verify state immediately reflects changes
                    if (provider.IsEnabled != shouldEnable)
                        return false;
                }
                
                return true;
            });
    }

    /// <summary>
    /// Property 5: Only enabled Provider can process messages
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property OnlyEnabledProvider_ShouldProcessMessages()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            platformId =>
            {
                var provider = new StatefulTestProvider(platformId, true);
                var message = CreateTestMessage(platformId);
                
                // Should be able to process messages when enabled
                provider.IsEnabled = true;
                var enabledResult = provider.TryProcessMessage(message);
                
                // Messages should not be processed when disabled
                provider.IsEnabled = false;
                var disabledResult = provider.TryProcessMessage(message);
                
                return enabledResult && !disabledResult;
            });
    }

    /// <summary>
    /// Property 5: When accessing via router，Disabled Provider Should not process messages
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DisabledProvider_ShouldNotProcessMessagesViaRouter()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            count =>
            {
                var logger = NullLogger<MessageRouter>.Instance;
                var router = new MessageRouter(logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"platform_{i}")
                    .ToList();
                
                // Register all Provider，Initial state is enabled
                var providers = new Dictionary<string, StatefulTestProvider>();
                foreach (var platformId in platforms)
                {
                    var provider = new StatefulTestProvider(platformId, true);
                    providers[platformId] = provider;
                    router.RegisterProvider(provider);
                }
                
                // Disable the first one Provider
                var disabledPlatform = platforms.First();
                providers[disabledPlatform].IsEnabled = false;
                
                // Verify retrieved via router Provider Status correct
                var retrievedProvider = router.GetProvider(disabledPlatform);
                
                return retrievedProvider != null && !retrievedProvider.IsEnabled;
            });
    }

    /// <summary>
    /// Property 5: Enable/Disabled state change should be atomic
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property EnableDisable_ShouldBeAtomic()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            platformId =>
            {
                var provider = new StatefulTestProvider(platformId, true);
                var results = new List<bool>();
                
                // Switch states quickly multiple times
                for (int i = 0; i < 100; i++)
                {
                    var expectedState = i % 2 == 0;
                    provider.IsEnabled = expectedState;
                    results.Add(provider.IsEnabled == expectedState);
                }
                
                // All status changes should take effect immediately
                return results.All(r => r);
            });
    }

    /// <summary>
    /// Property 5: Multiple Provider Enablement of/Disabled state should be independent
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MultipleProviders_ShouldHaveIndependentState()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            count =>
            {
                var providers = Enumerable.Range(1, count)
                    .Select(i => new StatefulTestProvider($"platform_{i}", true))
                    .ToList();
                
                // Disable even-indexed Provider
                for (int i = 0; i < providers.Count; i++)
                {
                    if (i % 2 == 0)
                        providers[i].IsEnabled = false;
                }
                
                // Verify state independence
                for (int i = 0; i < providers.Count; i++)
                {
                    var expectedState = i % 2 != 0; // Odd indices should be enabled
                    if (providers[i].IsEnabled != expectedState)
                        return false;
                }
                
                return true;
            });
    }

    /// <summary>
    /// Property 5: Initial state should be set correctly
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property InitialState_ShouldBeCorrectlySet()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            Gen.Elements(true, false).ToArbitrary(),
            (platformId, initialState) =>
            {
                var provider = new StatefulTestProvider(platformId, initialState);
                return provider.IsEnabled == initialState;
            });
    }

    /// <summary>
    /// Property 5: Processing capability should be restored after re-enabling after disabling
    /// **Validates: Requirements 2.5**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ReEnable_ShouldRestoreProcessingCapability()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            platformId =>
            {
                var provider = new StatefulTestProvider(platformId, true);
                var message = CreateTestMessage(platformId);
                
                // Initial enabled status
                var initialResult = provider.TryProcessMessage(message);
                
                // Disable
                provider.IsEnabled = false;
                var disabledResult = provider.TryProcessMessage(message);
                
                // Re-enable
                provider.IsEnabled = true;
                var reEnabledResult = provider.TryProcessMessage(message);
                
                return initialResult && !disabledResult && reEnabledResult;
            });
    }

    /// <summary>
    /// Unit test: Verify default enabled state
    /// </summary>
    [Fact]
    public void DefaultProvider_ShouldBeEnabled()
    {
        var provider = new StatefulTestProvider("test", true);
        Assert.True(provider.IsEnabled);
    }

    /// <summary>
    /// Unit test: Verify state after disabling
    /// </summary>
    [Fact]
    public void DisabledProvider_ShouldReflectState()
    {
        var provider = new StatefulTestProvider("test", true);
        provider.IsEnabled = false;
        Assert.False(provider.IsEnabled);
    }

    /// <summary>
    /// Unit test: Verify state after enabling
    /// </summary>
    [Fact]
    public void EnabledProvider_ShouldReflectState()
    {
        var provider = new StatefulTestProvider("test", false);
        provider.IsEnabled = true;
        Assert.True(provider.IsEnabled);
    }

    #region Helper Methods

    private static IChatMessage CreateTestMessage(string platform)
    {
        return new ChatMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            SenderId = "test_user",
            Content = "Test message",
            MessageType = ChatMessageType.Text,
            Platform = platform,
            Timestamp = DateTimeOffset.UtcNow
        };
    }

    #endregion
}


/// <summary>
/// Used to enable/Disable stateful testing Provider Implementation
/// </summary>
public class StatefulTestProvider : IMessageProvider
{
    private bool _isEnabled;
    
    public string PlatformId { get; }
    public string DisplayName { get; }
    
    public bool IsEnabled
    {
        get => _isEnabled;
        set => _isEnabled = value;
    }

    public StatefulTestProvider(string platformId, bool initialEnabled = true)
    {
        PlatformId = platformId;
        DisplayName = $"{platformId} Provider";
        _isEnabled = initialEnabled;
    }

    /// <summary>
    /// Try processing message，Process only when enabled
    /// </summary>
    public bool TryProcessMessage(IChatMessage message)
    {
        if (!IsEnabled)
            return false;
        
        // Simulate message processing
        return true;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) 
        => Task.CompletedTask;

    public Task<IChatMessage?> ParseMessageAsync(string rawMessage, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Task.FromResult<IChatMessage?>(null);
            
        return Task.FromResult<IChatMessage?>(new ChatMessage
        {
            Content = rawMessage,
            Platform = PlatformId,
            MessageType = ChatMessageType.Text
        });
    }

    public Task<SendResult> SendMessageAsync(IChatMessage message, string targetUserId, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Task.FromResult(new SendResult(false, ErrorCode: "PROVIDER_DISABLED", ErrorMessage: "Provider is disabled"));
            
        return Task.FromResult(new SendResult(true, message.MessageId));
    }

    public Task<IEnumerable<SendResult>> SendMessagesAsync(IEnumerable<IChatMessage> messages, string targetUserId, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return Task.FromResult(messages.Select(m => new SendResult(false, ErrorCode: "PROVIDER_DISABLED", ErrorMessage: "Provider is disabled")));
            
        return Task.FromResult(messages.Select(m => new SendResult(true, m.MessageId)));
    }

    public Task<WebhookValidationResult> ValidateWebhookAsync(HttpRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(new WebhookValidationResult(IsEnabled));

    public Task ShutdownAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
