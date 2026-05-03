using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using OpenDeepWiki.Services.Chat;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace OpenDeepWiki.Tests.Services.Chat;

/// <summary>
/// Property-based tests for ChatAppService.
/// Feature: doc-chat-assistant, Property 7: AppIdUniqueness
/// Validates: Requirements 12.2
/// </summary>
public class ChatAppServicePropertyTests
{
    private static readonly ILogger<ChatAppService> NullLogger = NullLogger<ChatAppService>.Instance;

    /// <summary>
    /// Property 7: AppIdUniqueness - GeneratedAppIdshould be globally unique
    /// For any number of generated AppIds, all should be unique.
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GenerateAppId_ShouldBeUnique()
    {
        return Prop.ForAll(
            Gen.Choose(2, 100).ToArbitrary(),
            count =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var appIds = Enumerable.Range(0, count)
                    .Select(_ => service.GenerateAppId())
                    .ToList();

                // All generated AppIds should be unique
                return appIds.Distinct().Count() == appIds.Count;
            });
    }

    /// <summary>
    /// Property 7: AppIdUniqueness - AppIdshould have the correct format
    /// For any generated AppId, it should have the correct format (app_ prefix + 24 hex chars).
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GenerateAppId_ShouldHaveCorrectFormat()
    {
        return Prop.ForAll(
            Gen.Constant(0).ToArbitrary(),
            _ =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var appId = service.GenerateAppId();

                // Should start with "app_"
                var hasCorrectPrefix = appId.StartsWith("app_");
                
                // Should have correct length (4 for "app_" + 24 hex chars = 28)
                var hasCorrectLength = appId.Length == 28;
                
                // The hex part should only contain valid hex characters
                var hexPart = appId[4..];
                var isValidHex = hexPart.All(c => char.IsAsciiHexDigitLower(c));

                return hasCorrectPrefix && hasCorrectLength && isValidHex;
            });
    }


    /// <summary>
    /// Property 7: AppIdUniqueness - AppSecretshould be globally unique
    /// For any number of generated AppSecrets, all should be unique.
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GenerateAppSecret_ShouldBeUnique()
    {
        return Prop.ForAll(
            Gen.Choose(2, 100).ToArbitrary(),
            count =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var secrets = Enumerable.Range(0, count)
                    .Select(_ => service.GenerateAppSecret())
                    .ToList();

                // All generated secrets should be unique
                return secrets.Distinct().Count() == secrets.Count;
            });
    }

    /// <summary>
    /// Property 7: AppIdUniqueness - AppSecretshould have the correct format
    /// For any generated AppSecret, it should have the correct format (sk_ prefix + 48 hex chars).
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GenerateAppSecret_ShouldHaveCorrectFormat()
    {
        return Prop.ForAll(
            Gen.Constant(0).ToArbitrary(),
            _ =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var secret = service.GenerateAppSecret();

                // Should start with "sk_"
                var hasCorrectPrefix = secret.StartsWith("sk_");
                
                // Should have correct length (3 for "sk_" + 48 hex chars = 51)
                var hasCorrectLength = secret.Length == 51;
                
                // The hex part should only contain valid hex characters
                var hexPart = secret[3..];
                var isValidHex = hexPart.All(c => char.IsAsciiHexDigitLower(c));

                return hasCorrectPrefix && hasCorrectLength && isValidHex;
            });
    }

    /// <summary>
    /// Property 7: AppIdUniqueness - Maintain uniqueness during bulk generation
    /// For a large number of generated AppIds, all should still be unique.
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 10)]
    public Property GenerateAppId_LargeScale_ShouldBeUnique()
    {
        return Prop.ForAll(
            Gen.Constant(1000).ToArbitrary(),
            count =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var appIds = Enumerable.Range(0, count)
                    .Select(_ => service.GenerateAppId())
                    .ToList();

                // All generated AppIds should be unique even at scale
                return appIds.Distinct().Count() == appIds.Count;
            });
    }

    /// <summary>
    /// Property 7: AppIdUniqueness - AppIdAndAppSecretshould be distinct from each other
    /// For any generated AppId and AppSecret pair, they should be different.
    /// Validates: Requirements 12.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GenerateAppIdAndSecret_ShouldBeDifferent()
    {
        return Prop.ForAll(
            Gen.Constant(0).ToArbitrary(),
            _ =>
            {
                var service = new ChatAppService(null!, NullLogger);

                var appId = service.GenerateAppId();
                var secret = service.GenerateAppSecret();

                // AppId and AppSecret should be different
                return appId != secret;
            });
    }
}
