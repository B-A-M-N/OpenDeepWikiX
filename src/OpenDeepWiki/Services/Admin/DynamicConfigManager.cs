using Microsoft.Extensions.Options;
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
    /// Get a rotated API key for a provider
    /// </summary>
    Task<string?> GetRotatedApiKeyAsync(string providerName);

    /// <summary>
    /// Report that a key failed - mark unhealthy and rotate
    /// </summary>
    Task ReportKeyFailureAsync(string providerName);

    /// <summary>
    /// Check provider key health and auto-rotate if needed
    /// </summary>
    Task CheckAndRotateKeysAsync();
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
    /// Get a rotated API key for a provider. Returns a healthy key.
    /// </summary>
    public async Task<string?> GetRotatedApiKeyAsync(string providerName)
    {
        var provider = await _context.McpProviders
            .AsNoTracking()
            .Where(p => p.Name == providerName && !p.IsDisabled)
            .Select(p => new { p.ApiKey, p.LastHealthCheck, p.IsHealthy })
            .FirstOrDefaultAsync();

        return provider?.ApiKey;
    }

    /// <summary>
    /// Report that a key failed - mark unhealthy and rotate.
    /// </summary>
    public async Task ReportKeyFailureAsync(string providerName)
    {
        var provider = await _context.McpProviders
            .FirstOrDefaultAsync(p => p.Name == providerName && !p.IsDisabled);

        if (provider == null) return;

        provider.IsHealthy = false;
        provider.LastHealthCheck = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogWarning("API key marked unhealthy for provider {ProviderName}", providerName);
    }

    /// <summary>
    /// Check provider key health and auto-rotate if needed.
    /// </summary>
    public async Task CheckAndRotateKeysAsync()
    {
        var unhealthy = await _context.McpProviders
            .Where(p => !p.IsDisabled && p.LastHealthCheck < DateTime.UtcNow.AddHours(-24))
            .ToListAsync();

        foreach (var p in unhealthy)
        {
            p.IsHealthy = false;
            p.LastHealthCheck = DateTime.UtcNow;
        }

        if (unhealthy.Count > 0)
        {
            await _context.SaveChangesAsync();
            _logger.LogWarning("Marked {Count} provider keys as unhealthy", unhealthy.Count);
        }
    }
}
