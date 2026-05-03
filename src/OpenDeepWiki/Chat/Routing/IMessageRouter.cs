using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Providers;

namespace OpenDeepWiki.Chat.Routing;

/// <summary>
/// Message router interface
/// Responsible for routing messages to the correct Provider
/// </summary>
public interface IMessageRouter
{
    /// <summary>
    /// Route inbound messages
    /// </summary>
    /// <param name="message">Inbound Message</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task RouteIncomingAsync(IChatMessage message, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Route outbound messages
    /// </summary>
    /// <param name="message">Outbound Message</param>
    /// <param name="targetUserId">Target userID</param>
    /// <param name="cancellationToken">Cancel token</param>
    Task RouteOutgoingAsync(IChatMessage message, string targetUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get specified platform's Provider
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <returns>Provider Instance，Return if not exists null</returns>
    IMessageProvider? GetProvider(string platform);
    
    /// <summary>
    /// Get all registered Provider
    /// </summary>
    /// <returns>All registered Provider Collection/Set</returns>
    IEnumerable<IMessageProvider> GetAllProviders();
    
    /// <summary>
    /// Register Provider
    /// </summary>
    /// <param name="provider">To register Provider</param>
    void RegisterProvider(IMessageProvider provider);
    
    /// <summary>
    /// Logout / Deregister Provider
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <returns>Whether logout was successful</returns>
    bool UnregisterProvider(string platform);
    
    /// <summary>
    /// Check if specified platform has registered ones Provider
    /// </summary>
    /// <param name="platform">Platform Identification</param>
    /// <returns>Whether it exists</returns>
    bool HasProvider(string platform);
}
