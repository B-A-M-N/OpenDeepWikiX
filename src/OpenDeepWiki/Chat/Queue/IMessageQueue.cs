namespace OpenDeepWiki.Chat.Queue;

/// <summary>
/// Message queue interface
/// Used to handle continuous message sending and platform rate limiting
/// </summary>
public interface IMessageQueue
{
    /// <summary>
    /// Enqueue message
    /// </summary>
    /// <param name="message">Message to enqueue</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task EnqueueAsync(QueuedMessage message, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Dequeue message（Get the next pending message）
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Queue message，Return if queue is empty null</returns>
    Task<QueuedMessage?> DequeueAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get queue length
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Number of pending messages in the queue</returns>
    Task<int> GetQueueLengthAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Mark message as completed
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task CompleteAsync(string messageId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Mark message as failed
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="reason">Failure reason</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task FailAsync(string messageId, string reason, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Add message to retry queue
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="delaySeconds">Delay seconds</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task RetryAsync(string messageId, int delaySeconds = 30, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get number of messages in the dead letter queue
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Number of messages in dead-letter queue</returns>
    Task<int> GetDeadLetterCountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get messages from the dead letter queue
    /// </summary>
    /// <param name="skip">Number of skipped messages</param>
    /// <param name="take">Number of messages fetched</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Dead-letter queue message list</returns>
    Task<IReadOnlyList<DeadLetterMessage>> GetDeadLetterMessagesAsync(
        int skip = 0, 
        int take = 100, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reprocess messages in dead-letter queue
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Whether it was successful</returns>
    Task<bool> ReprocessDeadLetterAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete messages from dead-letter queue
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Whether it was successful</returns>
    Task<bool> DeleteDeadLetterAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clear dead-letter queue
    /// </summary>
    /// <param name="cancellationToken">Cancel token</param>
    /// <returns>Number of deleted messages</returns>
    Task<int> ClearDeadLetterQueueAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Move message to dead letter queue
    /// </summary>
    /// <param name="messageId">MessageID</param>
    /// <param name="reason">Reason for moving</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task MoveToDeadLetterAsync(string messageId, string reason, CancellationToken cancellationToken = default);
}
