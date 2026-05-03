using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities.Tools;

/// <summary>
/// Agent Skills Configuration entity
/// Follow/Adhere to Anthropic Agent Skills Open Standards (agentskills.io)
/// Skill Store as folder，This entity only records metadata and management information
/// </summary>
public class SkillConfig : AggregateRoot<string>
{
    /// <summary>
    /// Skill Name（Unique identifier，Also the folder name）
    /// Standard/Specification：Maximum64Character，Lowercase letters only、Numbers and hyphens，Cannot start or end with a hyphen
    /// </summary>
    [Required]
    [StringLength(64)]
    [RegularExpression(@"^[a-z0-9]+(-[a-z0-9]+)*$", 
        ErrorMessage = "Name can only contain lowercase letters、Numbers and hyphens，And cannot start or end with a hyphen")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Skill Description（From SKILL.md frontmatter Parse）
    /// Standard/Specification：Maximum1024Character
    /// </summary>
    [Required]
    [StringLength(1024)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// License information（From SKILL.md frontmatter Parse）
    /// </summary>
    [StringLength(100)]
    public string? License { get; set; }

    /// <summary>
    /// Compatibility Requirements（From SKILL.md frontmatter Parse）
    /// Standard/Specification：Maximum500Character
    /// </summary>
    [StringLength(500)]
    public string? Compatibility { get; set; }

    /// <summary>
    /// Pre-approved tool list（Space separated，From SKILL.md frontmatter Parse）
    /// </summary>
    [StringLength(1000)]
    public string? AllowedTools { get; set; }

    /// <summary>
    /// Skill Relative path of the folder（Relative to skills Root directory）
    /// For example：code-review、data-analysis
    /// </summary>
    [Required]
    [StringLength(200)]
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>
    /// Whether it is enabled
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Sort Order
    /// </summary>
    public int SortOrder { get; set; } = 0;

    /// <summary>
    /// Author
    /// </summary>
    [StringLength(100)]
    public string? Author { get; set; }

    /// <summary>
    /// Version number
    /// </summary>
    [StringLength(20)]
    public new string Version { get; set; } = "1.0.0";

    /// <summary>
    /// Source Type
    /// </summary>
    public SkillSource Source { get; set; } = SkillSource.Local;

    /// <summary>
    /// Source URL（If imported from remote）
    /// </summary>
    [StringLength(500)]
    public string? SourceUrl { get; set; }

    /// <summary>
    /// Whether it contains scripts Directory / Catalog / Table of Contents
    /// </summary>
    public bool HasScripts { get; set; }

    /// <summary>
    /// Whether it contains references Directory / Catalog / Table of Contents
    /// </summary>
    public bool HasReferences { get; set; }

    /// <summary>
    /// Whether it contains assets Directory / Catalog / Table of Contents
    /// </summary>
    public bool HasAssets { get; set; }

    /// <summary>
    /// SKILL.md File Size（Byte）
    /// </summary>
    public long SkillMdSize { get; set; }

    /// <summary>
    /// Entire Skill Folder Size（Byte）
    /// </summary>
    public long TotalSize { get; set; }
}

/// <summary>
/// Skill Source Type
/// </summary>
public enum SkillSource
{
    /// <summary>
    /// Local upload
    /// </summary>
    Local = 0,

    /// <summary>
    /// From URL Import
    /// </summary>
    Remote = 1,

    /// <summary>
    /// Install from market
    /// </summary>
    Marketplace = 2
}
