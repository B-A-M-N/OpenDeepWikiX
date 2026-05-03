namespace OpenDeepWiki.Chat.Sessions;

/// <summary>
/// Session manager configuration options
/// </summary>
public class SessionManagerOptions
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "Chat:Session";
    
    /// <summary>
    /// Maximum history message count，Default100Item(s)
    /// </summary>
    public int MaxHistoryCount { get; set; } = 100;
    
    /// <summary>
    /// Session expiration time（Minutes），Default30Minutes
    /// </summary>
    public int SessionExpirationMinutes { get; set; } = 30;
    
    /// <summary>
    /// Cache expiration time（Minutes），Default10Minutes
    /// </summary>
    public int CacheExpirationMinutes { get; set; } = 10;
    
    /// <summary>
    /// Whether to enable caching，Default enabled
    /// </summary>
    public bool EnableCache { get; set; } = true;
}
