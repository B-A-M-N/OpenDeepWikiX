using System.ComponentModel.DataAnnotations;

namespace OpenDeepWiki.Entities;

/// <summary>
/// Chat assistant configuration entity
/// Store models configured by administrator、MCPs、Skillsetc. / Wait
/// </summary>
public class ChatAssistantConfig : AggregateRoot<Guid>
{
    /// <summary>
    /// Whether to enable chat assistant functionality
    /// </summary>
    public bool IsEnabled { get; set; } = false;

    /// <summary>
    /// Enabled modelsIDList（JSONArray）
    /// </summary>
    [StringLength(2000)]
    public string? EnabledModelIds { get; set; }

    /// <summary>
    /// EnabledMCP IDList（JSONArray）
    /// </summary>
    [StringLength(2000)]
    public string? EnabledMcpIds { get; set; }

    /// <summary>
    /// EnabledSkill IDList（JSONArray）
    /// </summary>
    [StringLength(2000)]
    public string? EnabledSkillIds { get; set; }

    /// <summary>
    /// Default ModelID
    /// </summary>
    [StringLength(100)]
    public string? DefaultModelId { get; set; }

    /// <summary>
    /// Whether to enable image upload functionality
    /// </summary>
    public bool EnableImageUpload { get; set; } = false;
}
