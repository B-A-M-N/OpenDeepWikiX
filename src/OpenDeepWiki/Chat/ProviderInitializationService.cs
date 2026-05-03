using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenDeepWiki.Chat.Providers;
using OpenDeepWiki.Chat.Routing;

namespace OpenDeepWiki.Chat;

/// <summary>
/// Provider Initialize background service
/// Responsible for initializing all upon application startup Provider and register to the router
/// Requirements: 2.2, 2.4
/// </summary>
public class ProviderInitializationService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProviderInitializationService> _logger;

    public ProviderInitializationService(
        IServiceProvider serviceProvider,
        ILogger<ProviderInitializationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Start initialization Chat Provider...");

        using var scope = _serviceProvider.CreateScope();
        var providers = scope.ServiceProvider.GetRequiredService<IEnumerable<IMessageProvider>>();
        var router = _serviceProvider.GetRequiredService<IMessageRouter>();

        foreach (var provider in providers)
        {
            try
            {
                _logger.LogInformation("Initializing Provider: {PlatformId} ({DisplayName})", 
                    provider.PlatformId, provider.DisplayName);

                await provider.InitializeAsync(cancellationToken);
                
                // Register to router
                router.RegisterProvider(provider);
                
                _logger.LogInformation("Provider {PlatformId} Initialization successful，Enabled: {IsEnabled}", 
                    provider.PlatformId, provider.IsEnabled);
            }
            catch (Exception ex)
            {
                // Requirements: 2.4 - Provider Log error on initialization failure and continue loading others Provider
                _logger.LogError(ex, "Provider {PlatformId} Initialization failed，Will continue to load others Provider", 
                    provider.PlatformId);
            }
        }

        _logger.LogInformation("Chat Provider Initialization complete，Co-registered {Count} Piece/Item Provider", 
            router.GetAllProviders().Count());
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Closing Chat Provider...");

        var router = _serviceProvider.GetRequiredService<IMessageRouter>();
        
        foreach (var provider in router.GetAllProviders())
        {
            try
            {
                await provider.ShutdownAsync(cancellationToken);
                _logger.LogInformation("Provider {PlatformId} Closed", provider.PlatformId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {PlatformId} Error occurred while closing", provider.PlatformId);
            }
        }

        _logger.LogInformation("Chat Provider All closed");
    }
}
