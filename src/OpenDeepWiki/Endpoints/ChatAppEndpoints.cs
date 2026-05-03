using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Services.Auth;
using OpenDeepWiki.Services.Chat;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// User application management endpoint
/// Provide ApplicationCRUD、Statistical query、Question records, etc.API
/// </summary>
public static class ChatAppEndpoints
{
    /// <summary>
    /// Register user application management endpoints
    /// </summary>
    public static IEndpointRouteBuilder MapChatAppEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/apps")
            .WithTags("User application")
            .RequireAuthorization();

        // Get user application list
        group.MapGet("/", GetUserAppsAsync)
            .WithName("GetUserApps")
            .WithSummary("Get application list for current user");

        // Create application
        group.MapPost("/", CreateAppAsync)
            .WithName("CreateApp")
            .WithSummary("Create new application");

        // Get application details
        group.MapGet("/{id:guid}", GetAppByIdAsync)
            .WithName("GetAppById")
            .WithSummary("Get application details");

        // Update application
        group.MapPut("/{id:guid}", UpdateAppAsync)
            .WithName("UpdateApp")
            .WithSummary("Update application configuration");

        // Delete application
        group.MapDelete("/{id:guid}", DeleteAppAsync)
            .WithName("DeleteApp")
            .WithSummary("Delete application");

        // Regenerate key
        group.MapPost("/{id:guid}/regenerate-secret", RegenerateSecretAsync)
            .WithName("RegenerateAppSecret")
            .WithSummary("Regenerate application key");

        // Get application statistics
        group.MapGet("/{id:guid}/statistics", GetAppStatisticsAsync)
            .WithName("GetAppStatistics")
            .WithSummary("Get application usage statistics");

        // Get question record
        group.MapGet("/{id:guid}/logs", GetAppLogsAsync)
            .WithName("GetAppLogs")
            .WithSummary("Get application question history");

        return app;
    }


    /// <summary>
    /// Get application list for current user
    /// </summary>
    private static async Task<IResult> GetUserAppsAsync(
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        var apps = await chatAppService.GetUserAppsAsync(userContext.UserId, cancellationToken);
        return Results.Ok(apps);
    }

    /// <summary>
    /// Create new application
    /// </summary>
    private static async Task<IResult> CreateAppAsync(
        [FromBody] CreateChatAppDto dto,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest(new { message = "App name cannot be empty" });
        }

        var app = await chatAppService.CreateAppAsync(userContext.UserId, dto, cancellationToken);
        return Results.Created($"/api/v1/apps/{app.Id}", app);
    }

    /// <summary>
    /// Get application details
    /// </summary>
    private static async Task<IResult> GetAppByIdAsync(
        Guid id,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        var app = await chatAppService.GetAppByIdAsync(id, userContext.UserId, cancellationToken);
        if (app == null)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        return Results.Ok(app);
    }


    /// <summary>
    /// Update application configuration
    /// </summary>
    private static async Task<IResult> UpdateAppAsync(
        Guid id,
        [FromBody] UpdateChatAppDto dto,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        var app = await chatAppService.UpdateAppAsync(id, userContext.UserId, dto, cancellationToken);
        if (app == null)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        return Results.Ok(app);
    }

    /// <summary>
    /// Delete application
    /// </summary>
    private static async Task<IResult> DeleteAppAsync(
        Guid id,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        var success = await chatAppService.DeleteAppAsync(id, userContext.UserId, cancellationToken);
        if (!success)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        return Results.NoContent();
    }

    /// <summary>
    /// Regenerate application key
    /// </summary>
    private static async Task<IResult> RegenerateSecretAsync(
        Guid id,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        var newSecret = await chatAppService.RegenerateSecretAsync(id, userContext.UserId, cancellationToken);
        if (newSecret == null)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        return Results.Ok(new { appSecret = newSecret });
    }


    /// <summary>
    /// Get application usage statistics
    /// </summary>
    private static async Task<IResult> GetAppStatisticsAsync(
        Guid id,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IAppStatisticsService statisticsService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        // Verify the app belongs to the user
        var app = await chatAppService.GetAppByIdAsync(id, userContext.UserId, cancellationToken);
        if (app == null)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        // Default to last 30 days if not specified
        var start = startDate ?? DateTime.UtcNow.AddDays(-30);
        var end = endDate ?? DateTime.UtcNow;

        var statistics = await statisticsService.GetStatisticsAsync(app.AppId, start, end, cancellationToken);
        return Results.Ok(statistics);
    }

    /// <summary>
    /// Get application question history
    /// </summary>
    private static async Task<IResult> GetAppLogsAsync(
        Guid id,
        [FromServices] IChatAppService chatAppService,
        [FromServices] IChatLogService chatLogService,
        [FromServices] IUserContext userContext,
        CancellationToken cancellationToken,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? keyword = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (string.IsNullOrEmpty(userContext.UserId))
        {
            return Results.Unauthorized();
        }

        // Verify the app belongs to the user
        var app = await chatAppService.GetAppByIdAsync(id, userContext.UserId, cancellationToken);
        if (app == null)
        {
            return Results.NotFound(new { message = "App does not exist" });
        }

        var query = new ChatLogQueryDto
        {
            AppId = app.AppId,
            StartDate = startDate,
            EndDate = endDate,
            Keyword = keyword,
            Page = page,
            PageSize = Math.Min(pageSize, 100) // Limit max page size
        };

        var logs = await chatLogService.GetLogsAsync(query, cancellationToken);
        return Results.Ok(logs);
    }
}
