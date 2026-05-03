namespace OpenDeepWiki.Chat.Providers.Feishu;

/// <summary>
/// Feishu (Lark) Provider Configuration options
/// </summary>
public class FeishuProviderOptions : ProviderOptions
{
    /// <summary>
    /// Feishu Application App ID
    /// </summary>
    public string AppId { get; set; } = string.Empty;
    
    /// <summary>
    /// Feishu Application App Secret
    /// </summary>
    public string AppSecret { get; set; } = string.Empty;
    
    /// <summary>
    /// Feishu (Lark) Verification Token（Used for verification Webhook Request）
    /// </summary>
    public string VerificationToken { get; set; } = string.Empty;
    
    /// <summary>
    /// Feishu (Lark) Encrypt Key（Used for message encryption/decryption，Optional）
    /// </summary>
    public string? EncryptKey { get; set; }
    
    /// <summary>
    /// Feishu (Lark) API Basic / Foundation URL
    /// </summary>
    public string ApiBaseUrl { get; set; } = "https://open.feishu.cn/open-apis";
    
    /// <summary>
    /// Access Token Cache time（second(s)），Default 7000 second(s)（Slightly smaller than Feishu's 7200 second validity period）
    /// </summary>
    public int TokenCacheSeconds { get; set; } = 7000;
}
