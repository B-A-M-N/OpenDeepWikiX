using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Repository assignment entity
/// </summary>
public class RepositoryAssignment : AggregateRoot<string>
{
    /// <summary>
    /// RepositoryID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string RepositoryId { get; set; } = string.Empty;

    /// <summary>
    /// DepartmentID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string DepartmentId { get; set; } = string.Empty;

    /// <summary>
    /// Assign UserID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string AssigneeUserId { get; set; } = string.Empty;

    /// <summary>
    /// Repository navigation property
    /// </summary>
    [ForeignKey("RepositoryId")]
    public virtual Repository? Repository { get; set; }

    /// <summary>
    /// Department navigation property
    /// </summary>
    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }

    /// <summary>
    /// Assign User Navigation Property
    /// </summary>
    [ForeignKey("AssigneeUserId")]
    public virtual User? AssigneeUser { get; set; }
}
