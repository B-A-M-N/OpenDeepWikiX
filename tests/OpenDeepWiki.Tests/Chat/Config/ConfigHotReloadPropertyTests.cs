using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OpenDeepWiki.Chat.Config;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Config;

/// <summary>
/// Property-based tests for config hot reload.
/// Feature: multi-platform-agent-chat, Property 18: Configure hot reload
/// Validates: Requirements 11.3
/// </summary>
public class ConfigHotReloadPropertyTests
{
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
            "custom"
        );
    }
    
    /// <summary>
    /// Generate valid display name
    /// </summary>
    private static Gen<string> GenerateValidDisplayName()
    {
        return Gen.Elements(
            "Feishu Bot",
            "QQ Bot",
            "WeChat Customer Service",
            "Test Provider",
            "Custom Platform"
        );
    }
    
    /// <summary>
    /// Create for testing ChatConfigService
    /// </summary>
    private static ChatConfigService CreateConfigService(TestConfigDbContext context)
    {
        var logger = new LoggerFactory().CreateLogger<ChatConfigService>();
        var encryptionOptions = Options.Create(new ConfigEncryptionOptions
        {
            EncryptionKey = "test-encryption-key-for-testing"
        });
        var encryption = new AesConfigEncryption(encryptionOptions);
        var changeNotifier = new Mock<IConfigChangeNotifier>().Object;
        
        return new ChatConfigService(context, encryption, changeNotifier, logger);
    }
    
    /// <summary>
    /// Create for testing ConfigChangeNotifier
    /// </summary>
    private static ConfigChangeNotifier CreateChangeNotifier()
    {
        var logger = new LoggerFactory().CreateLogger<ConfigChangeNotifier>();
        return new ConfigChangeNotifier(logger);
    }

    /// <summary>
    /// Property 18: Configure hot reload
    /// For any Configuration change，Configuration value obtained after change should reflect latest changes。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_UpdatedConfig_ShouldReflectChanges()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidDisplayName().ToArbitrary(),
            GenerateValidDisplayName().ToArbitrary(),
            (platform, originalName, updatedName) =>
            {
                if (originalName == updatedName) return true; // Skip cases with identical values
                
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                // Create original configuration
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = originalName,
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                service.SaveConfigAsync(config).Wait();
                
                // Update configuration
                config.DisplayName = updatedName;
                service.SaveConfigAsync(config).Wait();
                
                // Get latest configuration
                var loaded = service.GetConfigAsync(platform).Result;
                
                // should reflect the latest changes
                return loaded != null && loaded.DisplayName == updatedName;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// For any Configuration change，OnConfigChanged Callback should be triggered。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ConfigChange_ShouldTriggerCallback()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var callbackTriggered = false;
                var callbackPlatform = string.Empty;
                
                // Register callback
                using var subscription = service.OnConfigChanged(p =>
                {
                    callbackTriggered = true;
                    callbackPlatform = p;
                });
                
                // Save configuration
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = "Test",
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                service.SaveConfigAsync(config).Wait();
                
                // Callback should be triggered
                return callbackTriggered && callbackPlatform == platform;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// For any Configuration changes after unsubscription，Callback should not be triggered。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_UnsubscribedCallback_ShouldNotBeTrigger()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var callbackTriggered = false;
                
                // Register and unsubscribe immediately
                var subscription = service.OnConfigChanged(_ => callbackTriggered = true);
                subscription.Dispose();
                
                // Save configuration
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = "Test",
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                service.SaveConfigAsync(config).Wait();
                
                // Callback should not be triggered
                return !callbackTriggered;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// For any Configuration deleted，OnConfigChanged Callback should be triggered。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ConfigDelete_ShouldTriggerCallback()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                // Create configuration first
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = "Test",
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                service.SaveConfigAsync(config).Wait();
                
                var deleteCallbackTriggered = false;
                
                // Register callback
                using var subscription = service.OnConfigChanged(p =>
                {
                    if (p == platform)
                        deleteCallbackTriggered = true;
                });
                
                // Delete configuration
                service.DeleteConfigAsync(platform).Wait();
                
                // Callback should be triggered
                return deleteCallbackTriggered;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// For any ReloadConfig Call，OnConfigChanged Callback should be triggered。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ReloadConfig_ShouldTriggerCallback()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                // Create configuration first
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = "Test",
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                service.SaveConfigAsync(config).Wait();
                
                var reloadCallbackTriggered = false;
                
                // Register callback
                using var subscription = service.OnConfigChanged(p =>
                {
                    if (p == platform)
                        reloadCallbackTriggered = true;
                });
                
                // Triggered reload
                service.ReloadConfigAsync(platform).Wait();
                
                // Callback should be triggered
                return reloadCallbackTriggered;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// ConfigChangeNotifier should notify subscribers correctly。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ChangeNotifier_ShouldNotifySubscribers()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                var notifier = CreateChangeNotifier();
                
                var notified = false;
                ConfigChangeEvent? receivedEvent = null;
                
                // Subscription
                using var subscription = notifier.Subscribe(platform, e =>
                {
                    notified = true;
                    receivedEvent = e;
                });
                
                // Notify changes
                notifier.NotifyChange(platform, ConfigChangeType.Updated);
                
                // should receive notification
                return notified && 
                       receivedEvent != null && 
                       receivedEvent.Platform == platform &&
                       receivedEvent.ChangeType == ConfigChangeType.Updated;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// ConfigChangeNotifier Subscription null Platform should receive notifications from all platforms。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ChangeNotifier_NullPlatformSubscription_ShouldReceiveAllNotifications()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                var notifier = CreateChangeNotifier();
                
                var notificationCount = 0;
                
                // Subscribe to all platforms
                using var subscription = notifier.Subscribe(null, _ => notificationCount++);
                
                // Notify multiple platforms
                notifier.NotifyChange(platform, ConfigChangeType.Created);
                notifier.NotifyChange("other-platform", ConfigChangeType.Updated);
                
                // should receive all notifications
                return notificationCount == 2;
            });
    }
    
    /// <summary>
    /// Property 18: Configure hot reload
    /// ConfigChangeNotifier Subscribing to a specific platform should not receive notifications from other platforms。
    /// Validates: Requirements 11.3
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigHotReload_ChangeNotifier_SpecificPlatformSubscription_ShouldNotReceiveOtherNotifications()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                var notifier = CreateChangeNotifier();
                
                var notificationCount = 0;
                
                // Subscribe to a specific platform
                using var subscription = notifier.Subscribe(platform, _ => notificationCount++);
                
                // Notify other platforms
                notifier.NotifyChange("other-platform-1", ConfigChangeType.Created);
                notifier.NotifyChange("other-platform-2", ConfigChangeType.Updated);
                
                // Should not receive notifications
                return notificationCount == 0;
            });
    }
}
