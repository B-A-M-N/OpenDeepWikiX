namespace OpenDeepWiki.Chat.Queue;

/// <summary>
/// Message queue configuration options
/// </summary>
public class MessageQueueOptions
{
    /// <summary>
    /// Configuration section name
    /// </summary>
    public const string SectionName = "Chat:MessageQueue";
    
    /// <summary>
    /// Maximum retries
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
    
    /// <summary>
    /// Default retry delay（second(s)）
    /// </summary>
    public int DefaultRetryDelaySeconds { get; set; } = 30;
    
    /// <summary>
    /// Message sending interval（millisecond(s)）
    /// </summary>
    public int MessageIntervalMs { get; set; } = 500;
    
    /// <summary>
    /// Short message merging threshold（Character count）
    /// </summary>
    public int MergeThreshold { get; set; } = 500;
    
    /// <summary>
    /// Short message merging time window（millisecond(s)）
    /// </summary>
    public int MergeWindowMs { get; set; } = 2000;
}
