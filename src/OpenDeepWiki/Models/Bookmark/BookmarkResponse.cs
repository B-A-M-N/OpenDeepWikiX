namespace OpenDeepWiki.Models.Bookmark;

/// <summary>
/// Bookmark operation response
/// </summary>
public class BookmarkResponse
{
    /// <summary>
    /// Whether the operation was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message (only if failed)
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Bookmark record ID (only if successful)
    /// </summary>
    public string? BookmarkId { get; set; }
}
