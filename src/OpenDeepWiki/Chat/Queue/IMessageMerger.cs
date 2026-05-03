using OpenDeepWiki.Chat.Abstractions;

namespace OpenDeepWiki.Chat.Queue;

/// <summary>
/// Message merger interface
/// Used to merge multiple short messages into one
/// </summary>
public interface IMessageMerger
{
    /// <summary>
    /// Try merging messages
    /// </summary>
    /// <param name="messages">List of messages to merge</param>
    /// <returns>Merge results，If unable to merge, return original message</returns>
    MergeResult TryMerge(IReadOnlyList<IChatMessage> messages);
    
    /// <summary>
    /// Check if messages can be merged
    /// </summary>
    /// <param name="messages">List of messages to check</param>
    /// <returns>Whether it can be merged</returns>
    bool CanMerge(IReadOnlyList<IChatMessage> messages);
}

/// <summary>
/// Merge results
/// </summary>
/// <param name="WasMerged">Whether a merge was performed</param>
/// <param name="Messages">Result message list</param>
public record MergeResult(bool WasMerged, IReadOnlyList<IChatMessage> Messages);
