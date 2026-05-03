using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenDeepWiki.Entities;

/// <summary>
/// User-Department related entity
/// </summary>
public class UserDepartment : AggregateRoot<string>
{
    /// <summary>
    /// UserID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// DepartmentID
    /// </summary>
    [Required]
    [StringLength(36)]
    public string DepartmentId { get; set; } = string.Empty;

    /// <summary>
    /// Whether it is a department head
    /// </summary>
    public bool IsManager { get; set; } = false;

    /// <summary>
    /// User navigation property
    /// </summary>
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }

    /// <summary>
    /// Department navigation property
    /// </summary>
    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }
}
