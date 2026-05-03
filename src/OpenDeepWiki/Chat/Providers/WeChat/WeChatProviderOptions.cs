namespace OpenDeepWiki.Chat.Providers.WeChat;

/// <summary>
/// WeChat customer service Provider configuration options
/// </summary>
public class WeChatProviderOptions : ProviderOptions
{
    /// <summary>
    /// WeChat official account/mini program AppID
    /// </summary>
    public string AppId { get; set; } = string.Empty;
    
    /// <summary>
    /// WeChat official account/mini program AppSecret
    /// </summary>
    public string AppSecret { get; set; } = string.Empty;
    
    /// <summary>
    /// Token configured on the WeChat server (used to verify message source)
    /// </summary>
    public string Token { get; set; } = string.Empty;
    
    /// <summary>
    /// Message encryption/decryption key (EncodingAESKey)
    /// </summary>
    public string EncodingAesKey { get; set; } = string.Empty;
    
    /// <summary>
    /// WeChat API base URL
    /// </summary>
    public string ApiBaseUrl { get; set; } = "https://api.weixin.qq.com";
    
    /// <summary>
    /// Access Token cache time (seconds), default 7000 seconds (slightly less than WeChat's 7200 seconds validity)
    /// </summary>
    public int TokenCacheSeconds { get; set; } = 7000;
    
    /// <summary>
    /// Message encryption mode: plain (plaintext), compatible (compatible), safe (safe)
    /// </summary>
    public string EncryptMode { get; set; } = "safe";
}
