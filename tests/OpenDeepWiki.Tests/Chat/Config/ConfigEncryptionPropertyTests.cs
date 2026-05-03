using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Config;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Config;

/// <summary>
/// Property-based tests for sensitive config encryption.
/// Feature: multi-platform-agent-chat, Property 17: Sensitive configuration encryption
/// Validates: Requirements 11.4
/// </summary>
public class ConfigEncryptionPropertyTests
{
    /// <summary>
    /// Generate valid configuration data
    /// </summary>
    private static Gen<string> GenerateValidConfigData()
    {
        return Gen.Elements(
            """{"ApiKey": "sk-test-key-123456789"}""",
            """{"AppId": "app123", "AppSecret": "secret-very-long-value-456"}""",
            """{"Token": "token789", "Password": "super-secret-password"}""",
            """{"ClientId": "client1", "ClientSecret": "secret1", "RefreshToken": "refresh123"}""",
            "Simple text config",
            "Another config value with special chars: !@#$%^&*()",
            """{"nested": {"key": "value", "secret": "hidden"}}"""
        );
    }
    
    /// <summary>
    /// Generate valid encryption key
    /// </summary>
    private static Gen<string> GenerateValidEncryptionKey()
    {
        return Gen.Elements(
            "test-encryption-key-32-bytes-long",
            "another-key-for-testing-purposes",
            "short-key",
            "very-long-encryption-key-that-exceeds-32-bytes-in-length"
        );
    }
    
    /// <summary>
    /// Create encryption service
    /// </summary>
    private static AesConfigEncryption CreateEncryption(string key = "test-key")
    {
        var options = Options.Create(new ConfigEncryptionOptions
        {
            EncryptionKey = key
        });
        return new AesConfigEncryption(options);
    }

    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Configuration containing sensitive information，Encrypted value should be different from original value。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_EncryptedValue_ShouldDifferFromOriginal()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                var encrypted = encryption.Encrypt(configData);
                
                // Encrypted value should be different from original value
                return encrypted != configData;
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Encrypted configuration，Should be consistent with the original value after decryption。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_DecryptedValue_ShouldMatchOriginal()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                var encrypted = encryption.Encrypt(configData);
                var decrypted = encryption.Decrypt(encrypted);
                
                // Should be consistent with the original value after decryption
                return decrypted == configData;
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Encrypted configuration，IsEncrypted should return true。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_EncryptedValue_ShouldBeDetectedAsEncrypted()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                var encrypted = encryption.Encrypt(configData);
                
                // Encrypted value should be detected as encrypted
                return encryption.IsEncrypted(encrypted);
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Unencrypted configuration，IsEncrypted should return false。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_PlainValue_ShouldNotBeDetectedAsEncrypted()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                // Unencrypted values should not be detected as encrypted
                return !encryption.IsEncrypted(configData);
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Encrypted configuration，Repeated encryption should return the same value（Idempotency）。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_DoubleEncryption_ShouldBeIdempotent()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                var encrypted1 = encryption.Encrypt(configData);
                var encrypted2 = encryption.Encrypt(encrypted1);
                
                // Repeated encryption should return the same value
                return encrypted1 == encrypted2;
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Different encryption keys，Encryption results should be different。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_DifferentKeys_ShouldProduceDifferentResults()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption1 = CreateEncryption("key-one-for-testing");
                var encryption2 = CreateEncryption("key-two-for-testing");
                
                var encrypted1 = encryption1.Encrypt(configData);
                var encrypted2 = encryption2.Encrypt(configData);
                
                // Encryption results with different keys should be different
                return encrypted1 != encrypted2;
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Configurations encrypted with the same key，Decryption should be successful。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_SameKey_ShouldDecryptSuccessfully()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            GenerateValidEncryptionKey().ToArbitrary(),
            (configData, key) =>
            {
                var encryption = CreateEncryption(key);
                
                var encrypted = encryption.Encrypt(configData);
                var decrypted = encryption.Decrypt(encrypted);
                
                return decrypted == configData;
            });
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any Empty string，Encryption and decryption should return empty string。
    /// Validates: Requirements 11.4
    /// </summary>
    [Fact]
    public void ConfigEncryption_EmptyString_ShouldReturnEmptyString()
    {
        var encryption = CreateEncryption();
        
        var encrypted = encryption.Encrypt(string.Empty);
        var decrypted = encryption.Decrypt(string.Empty);
        
        Assert.Equal(string.Empty, encrypted);
        Assert.Equal(string.Empty, decrypted);
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// For any null Value，Encryption and decryption should return null。
    /// Validates: Requirements 11.4
    /// </summary>
    [Fact]
    public void ConfigEncryption_NullValue_ShouldReturnNull()
    {
        var encryption = CreateEncryption();
        
        var encrypted = encryption.Encrypt(null!);
        var decrypted = encryption.Decrypt(null!);
        
        Assert.Null(encrypted);
        Assert.Null(decrypted);
    }
    
    /// <summary>
    /// Property 17: Sensitive configuration encryption
    /// Verify encrypted value with "ENC:" Starting with prefix。
    /// Validates: Requirements 11.4
    /// </summary>
    [Property(MaxTest = 100)]
    public Property ConfigEncryption_EncryptedValue_ShouldHavePrefix()
    {
        return Prop.ForAll(
            GenerateValidConfigData().ToArbitrary(),
            configData =>
            {
                var encryption = CreateEncryption();
                
                var encrypted = encryption.Encrypt(configData);
                
                // Encrypted value should start with "ENC:" Starting with prefix
                return encrypted.StartsWith("ENC:");
            });
    }
}
