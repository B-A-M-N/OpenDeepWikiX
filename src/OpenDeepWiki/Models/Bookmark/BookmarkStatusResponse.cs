namespace OpenDeepWiki.Models.Bookmark;

/// <summary>
/// Bookmark status response
/// </summary>
public class BookmarkStatusResponse
{
    /// <summary>
    /// Whether it is bookmarked
    /// </summary>
    public bool IsBookmarked { get; set; }

    /// <summary>
    /// Bookmark time (only if bookmarked)
    /// </summary>
    public DateTime? BookmarkedAt { get; set; }
}
