using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Providers;
using OpenDeepWiki.Chat.Routing;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Routing;

/// <summary>
/// Feature: multi-platform-agent-chat, Property 4: Provider Routing correctness
/// Verify message should be routed to its Platform Field matching Provider
/// **Validates: Requirements 2.3, 7.2**
/// </summary>
public class ProviderRoutingPropertyTests
{
    private readonly ILogger<MessageRouter> _logger = NullLogger<MessageRouter>.Instance;

    #region Generators

    /// <summary>
    /// Generate valid platform identifier
    /// </summary>
    private static Gen<string> GenerateValidPlatform()
    {
        return Gen.Elements("feishu", "qq", "wechat", "telegram", "slack", "discord");
    }

    /// <summary>
    /// Number of generated platforms（1-6）
    /// </summary>
    private static Gen<int> GeneratePlatformCount()
    {
        return Gen.Choose(1, 6);
    }

    /// <summary>
    /// Generate unique platformID
    /// </summary>
    private static Gen<string> GenerateUniquePlatformId()
    {
        return Gen.Choose(1, 1000).Select(n => $"platform_{n}");
    }

    #endregion

    /// <summary>
    /// Property 4: ForArbitraryMessageAndRegisteredof / 's Provider Collection/Set，Message should be routed to its Platform Field matching Provider
    /// **Validates: Requirements 2.3, 7.2**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property MessageShouldBeRoutedToMatchingProvider()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            count =>
            {
                var router = new MessageRouter(_logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"platform_{i}")
                    .ToList();
                
                // Register all Provider
                foreach (var platformId in platforms)
                {
                    var provider = CreateTestProvider(platformId);
                    router.RegisterProvider(provider);
                }

                // Verify each platform can route correctly
                foreach (var platformId in platforms)
                {
                    var provider = router.GetProvider(platformId);
                    if (provider == null || provider.PlatformId != platformId)
                        return false;
                }

                return true;
            });
    }

    /// <summary>
    /// Property: registered Provider Quantity should be with GetAllProviders Returned count is consistent
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property RegisteredProviderCountShouldMatch()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            count =>
            {
                var router = new MessageRouter(_logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"platform_{i}")
                    .ToList();
                
                foreach (var platformId in platforms)
                {
                    var provider = CreateTestProvider(platformId);
                    router.RegisterProvider(provider);
                }

                return router.GetAllProviders().Count() == platforms.Count;
            });
    }


    /// <summary>
    /// Property: Unregistered platform should return... null
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property UnregisteredPlatformShouldReturnNull()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            GenerateUniquePlatformId().ToArbitrary(),
            (count, unregisteredPlatform) =>
            {
                var router = new MessageRouter(_logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"registered_{i}")
                    .ToList();
                
                // Register some Provider
                foreach (var platformId in platforms)
                {
                    var provider = CreateTestProvider(platformId);
                    router.RegisterProvider(provider);
                }

                // Ensure unregistered platforms are not in the registered list
                if (platforms.Contains(unregisteredPlatform))
                    return true; // Skip this test case

                return router.GetProvider(unregisteredPlatform) == null;
            });
    }

    /// <summary>
    /// Property: HasProvider should be consistent with GetProvider Consistent results
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property HasProviderShouldBeConsistentWithGetProvider()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (count, queryPlatform) =>
            {
                var router = new MessageRouter(_logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"platform_{i}")
                    .ToList();
                
                foreach (var platformId in platforms)
                {
                    var provider = CreateTestProvider(platformId);
                    router.RegisterProvider(provider);
                }

                var hasProvider = router.HasProvider(queryPlatform);
                var getProvider = router.GetProvider(queryPlatform);

                return hasProvider == (getProvider != null);
            });
    }

    /// <summary>
    /// Property: Logout / Deregister Provider Should be unable to retrieve after
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property UnregisteredProviderShouldNotBeAccessible()
    {
        return Prop.ForAll(
            GeneratePlatformCount().ToArbitrary(),
            count =>
            {
                var router = new MessageRouter(_logger, null!);
                var platforms = Enumerable.Range(1, count)
                    .Select(i => $"platform_{i}")
                    .ToList();
                
                // Register all Provider
                foreach (var platformId in platforms)
                {
                    var provider = CreateTestProvider(platformId);
                    router.RegisterProvider(provider);
                }

                // Select the first one to log out
                var platformToUnregister = platforms.First();
                var unregisterResult = router.UnregisterProvider(platformToUnregister);

                // Verify logout successful and cannot be retrieved again
                return unregisterResult && 
                       router.GetProvider(platformToUnregister) == null &&
                       !router.HasProvider(platformToUnregister);
            });
    }

    /// <summary>
    /// Property: Repeated registration for the same platform should update Provider
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Property(MaxTest = 100)]
    public Property DuplicateRegistrationShouldUpdateProvider()
    {
        return Prop.ForAll(
            GenerateUniquePlatformId().ToArbitrary(),
            platformId =>
            {
                var router = new MessageRouter(_logger, null!);
                
                // Register first Provider
                var provider1 = CreateTestProvider(platformId, "Provider 1");
                router.RegisterProvider(provider1);

                // Register second on same platform Provider
                var provider2 = CreateTestProvider(platformId, "Provider 2");
                router.RegisterProvider(provider2);

                // Verify retrieved is the latest Provider
                var currentProvider = router.GetProvider(platformId);
                return currentProvider != null && 
                       currentProvider.DisplayName == "Provider 2" &&
                       router.GetAllProviders().Count() == 1;
            });
    }

    /// <summary>
    /// Property: Platform identification matching should be case-insensitive
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Fact]
    public void PlatformIdMatching_ShouldBeCaseInsensitive()
    {
        var router = new MessageRouter(_logger, null!);
        
        // Register lowercase platform
        var provider = CreateTestProvider("feishu", "Feishu Provider");
        router.RegisterProvider(provider);

        // Query using different casing
        var result1 = router.GetProvider("feishu");
        var result2 = router.GetProvider("FEISHU");
        var result3 = router.GetProvider("Feishu");

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.NotNull(result3);
        Assert.Equal(result1.PlatformId, result2.PlatformId);
        Assert.Equal(result2.PlatformId, result3.PlatformId);
    }

    /// <summary>
    /// Property: Empty platform identifier should return null
    /// **Validates: Requirements 2.3**
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyPlatformId_ShouldReturnNull(string? platformId)
    {
        var router = new MessageRouter(_logger, null!);
        
        var result = router.GetProvider(platformId!);
        
        Assert.Null(result);
    }

    #region Helper Methods

    private static TestRoutingProvider CreateTestProvider(string platformId, string? displayName = null)
    {
        return new TestRoutingProvider(platformId, displayName ?? $"{platformId} Provider");
    }

    #endregion
}

/// <summary>
/// Simple for routing tests Provider Implementation
/// </summary>
public class TestRoutingProvider : IMessageProvider
{
    public string PlatformId { get; }
    public string DisplayName { get; }
    public bool IsEnabled { get; set; } = true;

    public TestRoutingProvider(string platformId, string displayName)
    {
        PlatformId = platformId;
        DisplayName = displayName;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default) 
        => Task.CompletedTask;

    public Task<IChatMessage?> ParseMessageAsync(string rawMessage, CancellationToken cancellationToken = default)
        => Task.FromResult<IChatMessage?>(new ChatMessage
        {
            Content = rawMessage,
            Platform = PlatformId,
            MessageType = ChatMessageType.Text
        });

    public Task<SendResult> SendMessageAsync(IChatMessage message, string targetUserId, CancellationToken cancellationToken = default)
        => Task.FromResult(new SendResult(true, message.MessageId));

    public Task<IEnumerable<SendResult>> SendMessagesAsync(IEnumerable<IChatMessage> messages, string targetUserId, CancellationToken cancellationToken = default)
        => Task.FromResult(messages.Select(m => new SendResult(true, m.MessageId)));

    public Task<WebhookValidationResult> ValidateWebhookAsync(HttpRequest request, CancellationToken cancellationToken = default)
        => Task.FromResult(new WebhookValidationResult(true));

    public Task ShutdownAsync(CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
