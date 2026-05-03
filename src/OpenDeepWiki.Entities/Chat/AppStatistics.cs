using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// App Statistics Entity
/// Record daily calls count、TokenConsumption and other statistics
/// </summary>
public class AppStatistics : AggregateRoot<Guid>
{
    /// <summary>
    /// Associated ApplicationID
    /// </summary>
    [Required]
    [StringLength(64)]
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// Statistical date
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Total requests
    /// </summary>
    public long RequestCount { get; set; } = 0;

    /// <summary>
    /// InputTokenQuantity
    /// </summary>
    public long InputTokens { get; set; } = 0;

    /// <summary>
    /// OutputTokenQuantity
    /// </summary>
    public long OutputTokens { get; set; } = 0;
}
