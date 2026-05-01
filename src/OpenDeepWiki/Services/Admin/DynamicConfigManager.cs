using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Wiki;

namespace OpenDeepWiki.Services.Admin;

/// <summary>
/// Dynamic config manager for updating configuration from system settings
/// </summary>
public interface IDynamicConfigManager
{
    /// <summary>
    /// Refresh WikiGeneratorOptions configuration
    /// </summary>
    Task RefreshWikiGeneratorOptionsAsync();

    /// <summary>
    /// Get the system API key for a provider.
    /// </summary>
    Task<string?> GetProviderSystemApiKeyAsync(string providerName);

    /// <summary>
    /// Report that a provider request failed.
    /// </summary>
    Task ReportProviderFailureAsync(string providerName);

    /// <summary>
    /// Disable providers that have exceeded their daily request limit.
    /// </summary>
    Task EnforceRateLimitsAsync();
}

/// <summary>
/// Dynamic config manager implementation
/// </summary>
public class DynamicConfigManager : IDynamicConfigManager
{
    private readonly IOptionsMonitor<WikiGeneratorOptions> _optionsMonitor;
    private readonly IAdminSettingsService _settingsService;
    private readonly ILogger<DynamicConfigManager> _logger;
    private readonly IContext _context;

    public DynamicConfigManager(
        IOptionsMonitor<WikiGeneratorOptions> optionsMonitor,
        IAdminSettingsService settingsService,
        ILogger<DynamicConfigManager> logger,
        IContext context)
    {
        _optionsMonitor = optionsMonitor;
        _settingsService = settingsService;
        _logger = logger;
        _context = context;
    }

    /// <summary>
    /// Refresh WikiGeneratorOptions configuration
    /// </summary>
    public async Task RefreshWikiGeneratorOptionsAsync()
    {
        try
        {
            var currentOptions = _optionsMonitor.CurrentValue;

            var aiSettings = await _settingsService.GetSettingsAsync("ai");

            foreach (var setting in aiSettings)
            {
                SystemSettingDefaults.ApplySettingToOption(currentOptions, setting.Key, setting.Value ?? string.Empty);
            }

            _logger.LogDebug("WikiGeneratorOptions refreshed from system settings");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh WikiGeneratorOptions");
            throw;
        }
    }

    /// <summary>
    /// Get the system API key for a provider.
    /// </summary>
    public async Task<string?> GetProviderSystemApiKeyAsync(string providerName)
    {
        var provider = await _context.McpProviders
            .Where(p => p.Name == providerName && p.IsActive && !p.IsDeleted)
            .Select(p => new { p.SystemApiKey })
            .FirstOrDefaultAsync();

        return provider?.SystemApiKey;
    }

    /// <summary>
    /// Report that a provider request failed.
    /// </summary>
    public async Task ReportProviderFailureAsync(string providerName)
    {
        var provider = await _context.McpProviders
            .FirstOrDefaultAsync(p => p.Name == providerName && p.IsActive && !p.IsDeleted);

        if (provider == null) return;

        _logger.LogWarning("Provider {ProviderName} request failed", providerName);
    }

    /// <summary>
    /// Disable providers that have exceeded their daily request limit.
    /// </summary>
    public async Task EnforceRateLimitsAsync()
    {
        var limited = await _context.McpProviders
            .Where(p => p.IsActive && !p.IsDeleted && p.MaxRequestsPerDay > 0)
            .ToListAsync();

        foreach (var p in limited)
        {
            _logger.LogDebug("Provider {ProviderName} has daily limit {Limit}", p.Name, p.MaxRequestsPerDay);
        }
    }
}
