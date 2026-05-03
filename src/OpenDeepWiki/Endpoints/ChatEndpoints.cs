using System.Text;
using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Chat.Config;
using OpenDeepWiki.Chat.Queue;
using OpenDeepWiki.Chat.Routing;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// Chat Endpoint log class（Used for generic loggers）
/// </summary>
public class ChatEndpointsLogger { }

/// <summary>
/// Chat System endpoint
/// Contain / Include Webhook Receiving and management endpoints
/// </summary>
public static class ChatEndpoints
{
    /// <summary>
    /// Register all Chat Related endpoints
    /// </summary>
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        // Webhook Endpoint group
        var webhookGroup = app.MapGroup("/api/chat/webhook")
            .WithTags("Chat Webhook");
        
        webhookGroup.MapWebhookEndpoints();
        
        // Management endpoint group
        var adminGroup = app.MapGroup("/api/chat/admin")
            .WithTags("Chat Manage / Management");
        
        adminGroup.MapChatAdminEndpoints();
        
        return app;
    }
    
    /// <summary>
    /// Register Webhook Endpoint
    /// </summary>
    private static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        // Feishu (Lark) Webhook
        app.MapPost("/feishu", HandleFeishuWebhookAsync)
            .WithName("FeishuWebhook")
            .WithSummary("Feishu Message Webhook")
            .AllowAnonymous();
        
        // QQ Robot / Bot Webhook
        app.MapPost("/qq", HandleQQWebhookAsync)
            .WithName("QQWebhook")
            .WithSummary("QQBot message Webhook")
            .AllowAnonymous();
        
        // WeChat Customer Service Webhook (GET Used for verification，POST Used for receiving messages)
        app.MapGet("/wechat", HandleWeChatVerificationAsync)
            .WithName("WeChatVerification")
            .WithSummary("WeChat Webhook Verification")
            .AllowAnonymous();
        
        app.MapPost("/wechat", HandleWeChatWebhookAsync)
            .WithName("WeChatWebhook")
            .WithSummary("WeChat customer service message Webhook")
            .AllowAnonymous();
        
        // Slack Webhook
        app.MapPost("/slack", HandleSlackWebhookAsync)
            .WithName("SlackWebhook")
            .WithSummary("Slack message Webhook")
            .AllowAnonymous();

        // General Webhook（Route based on platform parameters）
        app.MapPost("/{platform}", HandleGenericWebhookAsync)
            .WithName("GenericWebhook")
            .WithSummary("General message Webhook")
            .AllowAnonymous();
        
        return app;
    }
    
    /// <summary>
    /// Register management endpoints
    /// </summary>
    private static IEndpointRouteBuilder MapChatAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // Provider Configuration management
        app.MapGet("/providers", GetAllProvidersAsync)
            .WithName("GetAllProviders")
            .WithSummary("Get all Provider Configuration");
        
        app.MapGet("/providers/{platform}", GetProviderConfigAsync)
            .WithName("GetProviderConfig")
            .WithSummary("Get specified Provider Configuration");
        
        app.MapPost("/providers", SaveProviderConfigAsync)
            .WithName("SaveProviderConfig")
            .WithSummary("Save Provider Configuration");
        
        app.MapDelete("/providers/{platform}", DeleteProviderConfigAsync)
            .WithName("DeleteProviderConfig")
            .WithSummary("Delete Provider Configuration");
        
        app.MapPost("/providers/{platform}/enable", EnableProviderAsync)
            .WithName("EnableProvider")
            .WithSummary("Enable Provider");
        
        app.MapPost("/providers/{platform}/disable", DisableProviderAsync)
            .WithName("DisableProvider")
            .WithSummary("Disable Provider");
        
        app.MapPost("/providers/{platform}/reload", ReloadProviderConfigAsync)
            .WithName("ReloadProviderConfig")
            .WithSummary("Overload/Reload Provider Configuration");
        
        // Queue status monitoring
        app.MapGet("/queue/status", GetQueueStatusAsync)
            .WithName("GetQueueStatus")
            .WithSummary("Get queue status");
        
        app.MapGet("/queue/deadletter", GetDeadLetterMessagesAsync)
            .WithName("GetDeadLetterMessages")
            .WithSummary("Get dead letter queue message");
        
        app.MapPost("/queue/deadletter/{messageId}/reprocess", ReprocessDeadLetterAsync)
            .WithName("ReprocessDeadLetter")
            .WithSummary("Reprocess dead-letter message");
        
        app.MapDelete("/queue/deadletter/{messageId}", DeleteDeadLetterAsync)
            .WithName("DeleteDeadLetter")
            .WithSummary("Delete dead-letter message");
        
        app.MapDelete("/queue/deadletter", ClearDeadLetterQueueAsync)
            .WithName("ClearDeadLetterQueue")
            .WithSummary("Clear dead-letter queue");
        
        return app;
    }

    
    #region Webhook Processing method / handler
    
    /// <summary>
    /// Handle Feishu (Lark) Webhook
    /// </summary>
    private static async Task<IResult> HandleFeishuWebhookAsync(
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        return await HandlePlatformWebhookAsync("feishu", httpContext, messageRouter, logger);
    }
    
    /// <summary>
    /// Process / Handle QQ Robot / Bot Webhook
    /// </summary>
    private static async Task<IResult> HandleQQWebhookAsync(
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        return await HandlePlatformWebhookAsync("qq", httpContext, messageRouter, logger);
    }
    
    /// <summary>
    /// Process WeChat validation request (GET)
    /// </summary>
    private static async Task<IResult> HandleWeChatVerificationAsync(
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        var provider = messageRouter.GetProvider("wechat");
        if (provider == null)
        {
            logger.LogWarning("WeChat provider not registered");
            return Results.NotFound(new { error = "Provider not found" });
        }
        
        var validationResult = await provider.ValidateWebhookAsync(httpContext.Request);
        
        if (validationResult.IsValid && !string.IsNullOrEmpty(validationResult.Challenge))
        {
            // WeChat verification requires direct return echostr
            return Results.Text(validationResult.Challenge);
        }
        
        return Results.BadRequest(new { error = validationResult.ErrorMessage ?? "Validation failed" });
    }
    
    /// <summary>
    /// Process WeChat messages Webhook (POST)
    /// </summary>
    private static async Task<IResult> HandleWeChatWebhookAsync(
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        return await HandlePlatformWebhookAsync("wechat", httpContext, messageRouter, logger);
    }
    
    /// <summary>
    /// Handle Slack Webhook
    /// </summary>
    private static async Task<IResult> HandleSlackWebhookAsync(
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        return await HandlePlatformWebhookAsync("slack", httpContext, messageRouter, logger);
    }

    /// <summary>
    /// Handle common / general Webhook
    /// </summary>
    private static async Task<IResult> HandleGenericWebhookAsync(
        string platform,
        HttpContext httpContext,
        [FromServices] IMessageRouter messageRouter,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        return await HandlePlatformWebhookAsync(platform, httpContext, messageRouter, logger);
    }
    
    /// <summary>
    /// Unified platform Webhook Processing logic
    /// </summary>
    private static async Task<IResult> HandlePlatformWebhookAsync(
        string platform,
        HttpContext httpContext,
        IMessageRouter messageRouter,
        ILogger logger)
    {
        try
        {
            var provider = messageRouter.GetProvider(platform);
            if (provider == null)
            {
                logger.LogWarning("Provider not registered for platform: {Platform}", platform);
                return Results.NotFound(new { error = $"Provider not found for platform: {platform}" });
            }
            
            if (!provider.IsEnabled)
            {
                logger.LogWarning("Provider {Platform} is disabled", platform);
                return Results.BadRequest(new { error = $"Provider {platform} is disabled" });
            }
            
            // Verification Webhook Request
            var validationResult = await provider.ValidateWebhookAsync(httpContext.Request);
            
            // Handle validation request（Such as Feishu url_verification）
            if (validationResult.IsValid && !string.IsNullOrEmpty(validationResult.Challenge))
            {
                logger.LogDebug("Webhook validation challenge for {Platform}", platform);
                return Results.Json(new { challenge = validationResult.Challenge });
            }
            
            if (!validationResult.IsValid)
            {
                logger.LogWarning("Webhook validation failed for {Platform}: {Error}", 
                    platform, validationResult.ErrorMessage);
                return Results.BadRequest(new { error = validationResult.ErrorMessage ?? "Validation failed" });
            }
            
            // Read request body
            httpContext.Request.EnableBuffering();
            httpContext.Request.Body.Position = 0;
            using var reader = new StreamReader(httpContext.Request.Body, Encoding.UTF8);
            var rawMessage = await reader.ReadToEndAsync();
            
            // Parse message
            var message = await provider.ParseMessageAsync(rawMessage);
            
            if (message == null)
            {
                // Maybe a non-message event，Return success
                logger.LogDebug("No message parsed from {Platform} webhook, possibly non-message event", platform);
                return Results.Ok(new { status = "ok" });
            }
            
            // Route messages（Asynchronous Processing，Return confirmation immediately）
            _ = Task.Run(async () =>
            {
                try
                {
                    await messageRouter.RouteIncomingAsync(message);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to route message {MessageId} from {Platform}", 
                        message.MessageId, platform);
                }
            });
            
            logger.LogDebug("Message {MessageId} from {Platform} accepted for processing", 
                message.MessageId, platform);
            
            return Results.Ok(new { status = "ok", messageId = message.MessageId });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling webhook for platform: {Platform}", platform);
            return Results.Json(
                new { error = "Internal server error" }, 
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
    
    #endregion

    
    #region Management endpoint handler method
    
    /// <summary>
    /// Get all Provider Configuration
    /// </summary>
    private static async Task<IResult> GetAllProvidersAsync(
        [FromServices] IChatConfigService configService,
        [FromServices] IMessageRouter messageRouter)
    {
        var configs = await configService.GetAllConfigsAsync();
        var providers = messageRouter.GetAllProviders();
        
        var result = configs.Select(c => new ProviderStatusResponse
        {
            Platform = c.Platform,
            DisplayName = c.DisplayName,
            IsEnabled = c.IsEnabled,
            IsRegistered = providers.Any(p => p.PlatformId == c.Platform),
            WebhookUrl = c.WebhookUrl,
            MessageInterval = c.MessageInterval,
            MaxRetryCount = c.MaxRetryCount
        });
        
        return Results.Ok(result);
    }
    
    /// <summary>
    /// Get specified Provider Configuration
    /// </summary>
    private static async Task<IResult> GetProviderConfigAsync(
        string platform,
        [FromServices] IChatConfigService configService,
        [FromServices] IMessageRouter messageRouter)
    {
        var config = await configService.GetConfigAsync(platform);
        if (config == null)
        {
            return Results.NotFound(new { error = $"Provider config not found for platform: {platform}" });
        }
        
        var provider = messageRouter.GetProvider(platform);
        
        return Results.Ok(new ProviderStatusResponse
        {
            Platform = config.Platform,
            DisplayName = config.DisplayName,
            IsEnabled = config.IsEnabled,
            IsRegistered = provider != null,
            WebhookUrl = config.WebhookUrl,
            MessageInterval = config.MessageInterval,
            MaxRetryCount = config.MaxRetryCount,
            ConfigData = config.ConfigData // Note / Attention：Sensitive information should be desensitized
        });
    }
    
    /// <summary>
    /// Save Provider Configuration
    /// </summary>
    private static async Task<IResult> SaveProviderConfigAsync(
        [FromBody] ProviderConfigDto config,
        [FromServices] IChatConfigService configService)
    {
        // Verify configuration
        var validationResult = configService.ValidateConfig(config);
        if (!validationResult.IsValid)
        {
            return Results.BadRequest(new 
            { 
                error = "Configuration validation failed",
                errors = validationResult.Errors,
                missingFields = validationResult.MissingFields
            });
        }
        
        await configService.SaveConfigAsync(config);
        
        return Results.Ok(new { status = "ok", platform = config.Platform });
    }
    
    /// <summary>
    /// Delete Provider Configuration
    /// </summary>
    private static async Task<IResult> DeleteProviderConfigAsync(
        string platform,
        [FromServices] IChatConfigService configService)
    {
        var config = await configService.GetConfigAsync(platform);
        if (config == null)
        {
            return Results.NotFound(new { error = $"Provider config not found for platform: {platform}" });
        }
        
        await configService.DeleteConfigAsync(platform);
        
        return Results.Ok(new { status = "ok", platform });
    }
    
    /// <summary>
    /// Enable Provider
    /// </summary>
    private static async Task<IResult> EnableProviderAsync(
        string platform,
        [FromServices] IChatConfigService configService)
    {
        var config = await configService.GetConfigAsync(platform);
        if (config == null)
        {
            return Results.NotFound(new { error = $"Provider config not found for platform: {platform}" });
        }
        
        config.IsEnabled = true;
        await configService.SaveConfigAsync(config);
        
        // Triggered configuration reload
        await configService.ReloadConfigAsync(platform);
        
        return Results.Ok(new { status = "ok", platform, isEnabled = true });
    }
    
    /// <summary>
    /// Disable Provider
    /// </summary>
    private static async Task<IResult> DisableProviderAsync(
        string platform,
        [FromServices] IChatConfigService configService)
    {
        var config = await configService.GetConfigAsync(platform);
        if (config == null)
        {
            return Results.NotFound(new { error = $"Provider config not found for platform: {platform}" });
        }
        
        config.IsEnabled = false;
        await configService.SaveConfigAsync(config);
        
        // Triggered configuration reload
        await configService.ReloadConfigAsync(platform);
        
        return Results.Ok(new { status = "ok", platform, isEnabled = false });
    }
    
    /// <summary>
    /// Overload/Reload Provider Configuration
    /// </summary>
    private static async Task<IResult> ReloadProviderConfigAsync(
        string platform,
        [FromServices] IChatConfigService configService)
    {
        var config = await configService.GetConfigAsync(platform);
        if (config == null)
        {
            return Results.NotFound(new { error = $"Provider config not found for platform: {platform}" });
        }
        
        await configService.ReloadConfigAsync(platform);
        
        return Results.Ok(new { status = "ok", platform, message = "Configuration reloaded" });
    }
    
    #endregion

    
    #region Queue monitoring endpoint handler method
    
    /// <summary>
    /// Get queue status
    /// </summary>
    private static async Task<IResult> GetQueueStatusAsync(
        [FromServices] IMessageQueue messageQueue)
    {
        var queueLength = await messageQueue.GetQueueLengthAsync();
        var deadLetterCount = await messageQueue.GetDeadLetterCountAsync();
        
        return Results.Ok(new QueueStatusResponse
        {
            PendingCount = queueLength,
            DeadLetterCount = deadLetterCount,
            Timestamp = DateTimeOffset.UtcNow
        });
    }
    
    /// <summary>
    /// Get dead letter queue message
    /// </summary>
    private static async Task<IResult> GetDeadLetterMessagesAsync(
        [FromQuery] int skip,
        [FromQuery] int take,
        [FromServices] IMessageQueue messageQueue)
    {
        if (take <= 0) take = 20;
        if (take > 100) take = 100;
        if (skip < 0) skip = 0;
        
        var messages = await messageQueue.GetDeadLetterMessagesAsync(skip, take);
        var total = await messageQueue.GetDeadLetterCountAsync();
        
        return Results.Ok(new DeadLetterListResponse
        {
            Messages = messages.Select(m => new DeadLetterMessageResponse
            {
                MessageId = m.Id,
                Platform = m.Message.Platform,
                TargetUserId = m.TargetUserId,
                Content = m.Message.Content,
                FailureReason = m.ErrorMessage ?? string.Empty,
                RetryCount = m.RetryCount,
                CreatedAt = m.CreatedAt,
                FailedAt = m.FailedAt
            }).ToList(),
            Total = total,
            Skip = skip,
            Take = take
        });
    }
    
    /// <summary>
    /// Reprocess dead-letter message
    /// </summary>
    private static async Task<IResult> ReprocessDeadLetterAsync(
        string messageId,
        [FromServices] IMessageQueue messageQueue,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        var success = await messageQueue.ReprocessDeadLetterAsync(messageId);
        
        if (!success)
        {
            return Results.NotFound(new { error = $"Dead letter message not found: {messageId}" });
        }
        
        logger.LogInformation("Dead letter message {MessageId} requeued for processing", messageId);
        
        return Results.Ok(new { status = "ok", messageId, message = "Message requeued for processing" });
    }
    
    /// <summary>
    /// Delete dead-letter message
    /// </summary>
    private static async Task<IResult> DeleteDeadLetterAsync(
        string messageId,
        [FromServices] IMessageQueue messageQueue,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        var success = await messageQueue.DeleteDeadLetterAsync(messageId);
        
        if (!success)
        {
            return Results.NotFound(new { error = $"Dead letter message not found: {messageId}" });
        }
        
        logger.LogInformation("Dead letter message {MessageId} deleted", messageId);
        
        return Results.Ok(new { status = "ok", messageId, message = "Message deleted" });
    }
    
    /// <summary>
    /// Clear dead-letter queue
    /// </summary>
    private static async Task<IResult> ClearDeadLetterQueueAsync(
        [FromServices] IMessageQueue messageQueue,
        [FromServices] ILogger<ChatEndpointsLogger> logger)
    {
        var count = await messageQueue.ClearDeadLetterQueueAsync();
        
        logger.LogInformation("Dead letter queue cleared, {Count} messages deleted", count);
        
        return Results.Ok(new { status = "ok", deletedCount = count });
    }
    
    #endregion
}

#region Response model

/// <summary>
/// Provider Status response
/// </summary>
public class ProviderStatusResponse
{
    public string Platform { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public bool IsRegistered { get; set; }
    public string? WebhookUrl { get; set; }
    public int MessageInterval { get; set; }
    public int MaxRetryCount { get; set; }
    public string? ConfigData { get; set; }
}

/// <summary>
/// Queue status response
/// </summary>
public class QueueStatusResponse
{
    public int PendingCount { get; set; }
    public int DeadLetterCount { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}

/// <summary>
/// Dead-letter message list response
/// </summary>
public class DeadLetterListResponse
{
    public List<DeadLetterMessageResponse> Messages { get; set; } = new();
    public int Total { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}

/// <summary>
/// Dead-letter message response
/// </summary>
public class DeadLetterMessageResponse
{
    public string MessageId { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string TargetUserId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string FailureReason { get; set; } = string.Empty;
    public int RetryCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset FailedAt { get; set; }
}

#endregion
