namespace OpenDeepWiki.Models.Subscription;

/// <summary>
/// Subscription status response
/// </summary>
public class SubscriptionStatusResponse
{
    /// <summary>
    /// Whether it is subscribed
    /// </summary>
    public bool IsSubscribed { get; set; }

    /// <summary>
    /// Subscription time (only if subscribed)
    /// </summary>
    public DateTime? SubscribedAt { get; set; }
}
