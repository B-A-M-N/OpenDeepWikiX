using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Incremental update task status
/// </summary>
public enum IncrementalUpdateStatus
{
    /// <summary>
    /// Waiting for processing
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Processing
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Processing complete
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Processing failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Cancelled
    /// </summary>
    Cancelled = 4
}

/// <summary>
/// Incremental update task entity
/// Track status of incremental update tasks
/// </summary>
public class IncrementalUpdateTask : AggregateRoot<string>
{
    /// <summary>
    /// RepositoryID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string RepositoryId { get; set; } = string.Empty;

    /// <summary>
    /// BranchID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string BranchId { get; set; } = string.Empty;

    /// <summary>
    /// Last processed Commit ID
    /// </summary>
    [StringLength(40)]
    public string? PreviousCommitId { get; set; }

    /// <summary>
    /// Current Target Commit ID
    /// </summary>
    [StringLength(40)]
    public string? TargetCommitId { get; set; }

    /// <summary>
    /// Task Status
    /// </summary>
    public IncrementalUpdateStatus Status { get; set; } = IncrementalUpdateStatus.Pending;

    /// <summary>
    /// Task Priority (Larger values indicate higher priority)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Whether it is manually triggered
    /// </summary>
    public bool IsManualTrigger { get; set; } = false;

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// Error information
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Start processing time
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// Completion time
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Repository navigation property
    /// </summary>
    [ForeignKey("RepositoryId")]
    public virtual Repository? Repository { get; set; }

    /// <summary>
    /// Branch navigation property
    /// </summary>
    [ForeignKey("BranchId")]
    public virtual RepositoryBranch? Branch { get; set; }
}
