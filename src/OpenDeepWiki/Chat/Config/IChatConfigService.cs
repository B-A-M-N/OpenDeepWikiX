namespace OpenDeepWiki.Chat.Config;

/// <summary>
/// Chat Configuration service interface
/// Provide Provider Management features of configuration
/// </summary>
public interface IChatConfigService
{
    /// <summary>
    /// Get configuration of the specified platform
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Configuration object，Return if not exists null</returns>
    Task<ProviderConfigDto?> GetConfigAsync(string platform, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get all configurations
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>List of all configurations</returns>
    Task<IEnumerable<ProviderConfigDto>> GetAllConfigsAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Save configuration（Add or Update）
    /// </summary>
    /// <param name="config">Configuration object</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task SaveConfigAsync(ProviderConfigDto config, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Delete configuration
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task DeleteConfigAsync(string platform, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Verify configuration integrity
    /// </summary>
    /// <param name="config">Configuration object</param>
    /// <returns>Verification result</returns>
    ConfigValidationResult ValidateConfig(ProviderConfigDto config);
    
    /// <summary>
    /// Verify all configurations
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Verification result list</returns>
    Task<IEnumerable<ConfigValidationResult>> ValidateAllConfigsAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Register configuration change callback
    /// </summary>
    /// <param name="callback">Callback function</param>
    /// <returns>Unregistered IDisposable</returns>
    IDisposable OnConfigChanged(Action<string> callback);
    
    /// <summary>
    /// Triggered configuration reload
    /// </summary>
    /// <param name="platform">Platform Identification，If set to null Then reload all configurations</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task ReloadConfigAsync(string? platform = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Provider Configuration DTO
/// </summary>
public class ProviderConfigDto
{
    /// <summary>
    /// Platform Identification
    /// </summary>
    public string Platform { get; set; } = string.Empty;
    
    /// <summary>
    /// Display name
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsEnabled { get; set; } = true;
    
    /// <summary>
    /// Configuration data（Plaintext JSON）
    /// </summary>
    public string ConfigData { get; set; } = string.Empty;
    
    /// <summary>
    /// Webhook URL
    /// </summary>
    public string? WebhookUrl { get; set; }
    
    /// <summary>
    /// Message sending interval（millisecond(s)）
    /// </summary>
    public int MessageInterval { get; set; } = 500;
    
    /// <summary>
    /// Maximum retries
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
}

/// <summary>
/// Configuration validation result
/// </summary>
public class ConfigValidationResult
{
    /// <summary>
    /// Platform Identification
    /// </summary>
    public string Platform { get; set; } = string.Empty;
    
    /// <summary>
    /// Whether verification passed
    /// </summary>
    public bool IsValid { get; set; }
    
    /// <summary>
    /// Error information list
    /// </summary>
    public List<string> Errors { get; set; } = new();
    
    /// <summary>
    /// Missing configuration item
    /// </summary>
    public List<string> MissingFields { get; set; } = new();
    
    /// <summary>
    /// Create successful validation result
    /// </summary>
    public static ConfigValidationResult Success(string platform) => new()
    {
        Platform = platform,
        IsValid = true
    };
    
    /// <summary>
    /// Create failed validation result
    /// </summary>
    public static ConfigValidationResult Failure(string platform, params string[] errors) => new()
    {
        Platform = platform,
        IsValid = false,
        Errors = errors.ToList()
    };
}
