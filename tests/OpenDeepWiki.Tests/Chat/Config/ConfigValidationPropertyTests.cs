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
/// Property-based tests for config validation completeness.
/// Feature: multi-platform-agent-chat, Property 19: Configuration validation integrity
/// Validates: Requirements 11.5
/// </summary>
public class ConfigValidationPropertyTests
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
        ).Where(s => !string.IsNullOrEmpty(s));
    }
    
    /// <summary>
    /// Generate complete Feishu configuration data
    /// </summary>
    private static Gen<string> GenerateCompleteFeishuConfigData()
    {
        return Gen.Constant("""{"AppId": "app123", "AppSecret": "secret456"}""");
    }
    
    /// <summary>
    /// Generate complete QQ Configuration data
    /// </summary>
    private static Gen<string> GenerateCompleteQQConfigData()
    {
        return Gen.Constant("""{"AppId": "app123", "Token": "token456"}""");
    }
    
    /// <summary>
    /// Generate complete WeChat configuration data
    /// </summary>
    private static Gen<string> GenerateCompleteWeChatConfigData()
    {
        return Gen.Constant("""{"AppId": "app123", "AppSecret": "secret456", "Token": "token789", "EncodingAesKey": "aeskey123"}""");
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
    /// Property 19: Configuration validation integrity
    /// For any Missing Platform Configuration of，Verification should fail and return clear error message。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_MissingPlatform_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            displayName =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = string.Empty, // Missing Platform
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail，And error message should contain Platform
                return !result.IsValid && 
                       result.MissingFields.Contains("Platform");
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Missing DisplayName Configuration of，Verification should fail and return clear error message。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_MissingDisplayName_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            platform =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = string.Empty, // Missing DisplayName
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail，And error message should contain DisplayName
                return !result.IsValid && 
                       result.MissingFields.Contains("DisplayName");
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Negative MessageInterval，Verification should fail。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_NegativeMessageInterval_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidDisplayName().ToArbitrary(),
            Gen.Choose(-1000, -1).ToArbitrary(),
            (platform, displayName, messageInterval) =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = messageInterval, // Negative number
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail
                return !result.IsValid && 
                       result.Errors.Any(e => e.Contains("MessageInterval"));
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Negative MaxRetryCount，Verification should fail。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_NegativeMaxRetryCount_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidPlatform().ToArbitrary(),
            GenerateValidDisplayName().ToArbitrary(),
            Gen.Choose(-100, -1).ToArbitrary(),
            (platform, displayName, maxRetryCount) =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = platform,
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"ApiKey": "test"}""",
                    MessageInterval = 500,
                    MaxRetryCount = maxRetryCount // Negative number
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail
                return !result.IsValid && 
                       result.Errors.Any(e => e.Contains("MaxRetryCount"));
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Feishu Platform Missing AppId Configuration of，Verification should fail and point out missing fields。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_FeishuMissingAppId_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            displayName =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "feishu",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"AppSecret": "secret456"}""", // Missing AppId
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail，And should indicate missing AppId
                return !result.IsValid && 
                       result.MissingFields.Contains("AppId");
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Feishu Platform Missing AppSecret Configuration of，Verification should fail and point out missing fields。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_FeishuMissingAppSecret_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            displayName =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "feishu",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"AppId": "app123"}""", // Missing AppSecret
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail，And should indicate missing AppSecret
                return !result.IsValid && 
                       result.MissingFields.Contains("AppSecret");
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Full Feishu configuration，Verification should pass。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_CompleteFeishuConfig_ShouldPass()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            GenerateCompleteFeishuConfigData().ToArbitrary(),
            (displayName, configData) =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "feishu",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = configData,
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should pass
                return result.IsValid;
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any QQ Platform configuration missing required fields，Verification should fail。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_QQMissingRequiredFields_ShouldFail()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            displayName =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "qq",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = """{"SomeOtherField": "value"}""", // Missing AppId And Token
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should fail
                return !result.IsValid && 
                       (result.MissingFields.Contains("AppId") || result.MissingFields.Contains("Token"));
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Complete QQ Configuration，Verification should pass。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_CompleteQQConfig_ShouldPass()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            GenerateCompleteQQConfigData().ToArbitrary(),
            (displayName, configData) =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "qq",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = configData,
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should pass
                return result.IsValid;
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Full WeChat configuration，Verification should pass。
    /// Validates: Requirements 11.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigValidation_CompleteWeChatConfig_ShouldPass()
    {
        return Prop.ForAll(
            GenerateValidDisplayName().ToArbitrary(),
            GenerateCompleteWeChatConfigData().ToArbitrary(),
            (displayName, configData) =>
            {
                using var context = TestConfigDbContext.Create();
                var service = CreateConfigService(context);
                
                var config = new ProviderConfigDto
                {
                    Platform = "wechat",
                    DisplayName = displayName,
                    IsEnabled = true,
                    ConfigData = configData,
                    MessageInterval = 500,
                    MaxRetryCount = 3
                };
                
                var result = service.ValidateConfig(config);
                
                // Verification should pass
                return result.IsValid;
            });
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// For any Custom platform configuration（No specific required fields），Verification should pass。
    /// Validates: Requirements 11.5
    /// </summary>
    [Fact]
    public void ConfigValidation_CustomPlatformConfig_ShouldPass()
    {
        using var context = TestConfigDbContext.Create();
        var service = CreateConfigService(context);
        
        var displayNames = new[] { "Feishu Bot", "QQ Bot", "WeChat Customer Service", "Test Provider", "Custom Platform" };
        
        foreach (var displayName in displayNames)
        {
            var config = new ProviderConfigDto
            {
                Platform = "custom",
                DisplayName = displayName,
                IsEnabled = true,
                ConfigData = """{"AnyField": "anyValue"}""",
                MessageInterval = 500,
                MaxRetryCount = 3
            };
            
            var result = service.ValidateConfig(config);
            
            // Custom platform has no specific required fields，should pass
            Assert.True(result.IsValid, $"Config with DisplayName '{displayName}' should be valid");
        }
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// ValidateAllConfigs should validate all saved configurations。
    /// Validates: Requirements 11.5
    /// </summary>
    [Fact]
    public async Task ConfigValidation_ValidateAllConfigs_ShouldValidateAllSavedConfigs()
    {
        using var context = TestConfigDbContext.Create();
        var service = CreateConfigService(context);
        
        // Save multiple configurations
        await service.SaveConfigAsync(new ProviderConfigDto
        {
            Platform = "feishu",
            DisplayName = "Feishu (Lark)",
            IsEnabled = true,
            ConfigData = """{"AppId": "app1", "AppSecret": "secret1"}""",
            MessageInterval = 500,
            MaxRetryCount = 3
        });
        
        await service.SaveConfigAsync(new ProviderConfigDto
        {
            Platform = "qq",
            DisplayName = "QQ",
            IsEnabled = true,
            ConfigData = """{"AppId": "app2", "Token": "token2"}""",
            MessageInterval = 500,
            MaxRetryCount = 3
        });
        
        // Verify all configurations
        var results = (await service.ValidateAllConfigsAsync()).ToList();
        
        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.True(r.IsValid));
    }
    
    /// <summary>
    /// Property 19: Configuration validation integrity
    /// ConfigValidator Static method should correctly validate configuration。
    /// Validates: Requirements 11.5
    /// </summary>
    [Fact]
    public void ConfigValidation_StaticValidator_ShouldValidateCorrectly()
    {
        var validConfig = new ProviderConfigDto
        {
            Platform = "feishu",
            DisplayName = "Feishu (Lark)",
            IsEnabled = true,
            ConfigData = """{"AppId": "app1", "AppSecret": "secret1"}""",
            MessageInterval = 500,
            MaxRetryCount = 3
        };
        
        var invalidConfig = new ProviderConfigDto
        {
            Platform = string.Empty,
            DisplayName = string.Empty,
            IsEnabled = true,
            ConfigData = """{"ApiKey": "test"}""",
            MessageInterval = -1,
            MaxRetryCount = -1
        };
        
        var validResult = ConfigValidator.Validate(validConfig);
        var invalidResult = ConfigValidator.Validate(invalidConfig);
        
        Assert.True(validResult.IsValid);
        Assert.False(invalidResult.IsValid);
        Assert.Contains("Platform", invalidResult.MissingFields);
        Assert.Contains("DisplayName", invalidResult.MissingFields);
    }
}
