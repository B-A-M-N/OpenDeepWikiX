using Microsoft.Extensions.DependencyInjection;
using OpenDeepWiki.Models.Recommendation;
using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Services.Recommendation;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// Recommendation endpoints (manually mapped)
/// </summary>
public static class RecommendationEndpoints
{
    public static IEndpointRouteBuilder MapRecommendationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/recommendations")
            .WithTags("Recommendation")
            .WithOpenApi();

        // Get recommendations
        group.MapGet("/", async (
            [FromQuery] string? userId,
            [FromQuery] string? strategy,
            [FromQuery] string? language,
            [FromQuery] int? limit,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var actualLimit = limit ?? 20;
                if (actualLimit < 1) actualLimit = 20;
                if (actualLimit > 100) actualLimit = 100;

                var request = new RecommendationRequest
                {
                    UserId = userId,
                    Limit = actualLimit,
                    Strategy = strategy ?? "default",
                    LanguageFilter = language
                };

                var result = await recommendationService.GetRecommendationsAsync(request, cancellationToken);
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("GetRecommendations")
        .WithSummary("Get recommended repositories")
        .WithDescription("Supports strategies: default, popular, personalized, explore")
        .Produces<RecommendationResponse>(200)
        .Produces(500);

        // Get popular repositories
        group.MapGet("/popular", async (
            [FromQuery] string? language,
            [FromQuery] int? limit,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var actualLimit = limit ?? 20;
                if (actualLimit < 1) actualLimit = 20;
                if (actualLimit > 100) actualLimit = 100;

                var request = new RecommendationRequest
                {
                    UserId = null,
                    Limit = actualLimit,
                    Strategy = "popular",
                    LanguageFilter = language
                };

                var result = await recommendationService.GetRecommendationsAsync(request, cancellationToken);
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("GetPopularRepos")
        .WithSummary("Get popular repositories")
        .Produces<RecommendationResponse>(200)
        .Produces(500);

        // Get available languages
        group.MapGet("/languages", async (
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await recommendationService.GetAvailableLanguagesAsync(cancellationToken);
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("GetAvailableLanguages")
        .WithSummary("Get available programming languages")
        .Produces<AvailableLanguagesResponse>(200)
        .Produces(500);

        // Record user activity
        group.MapPost("/activity", async (
            [FromBody] RecordActivityRequest request,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.UserId))
                    return Results.BadRequest(new { error = "User ID cannot be empty" });
                if (string.IsNullOrWhiteSpace(request.ActivityType))
                    return Results.BadRequest(new { error = "Activity type cannot be empty" });

                var success = await recommendationService.RecordActivityAsync(request, cancellationToken);
                return Results.Ok(new RecordActivityResponse
                {
                    Success = success,
                    ErrorMessage = success ? null : "Failed to record activity"
                });
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("RecordActivity")
        .WithSummary("Record user activity")
        .Produces<RecordActivityResponse>(200)
        .Produces(400)
        .Produces(500);

        // Mark repository as not interested
        group.MapPost("/dislike", async (
            [FromBody] DislikeRequest request,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.UserId))
                    return Results.BadRequest(new { error = "User ID cannot be empty" });
                if (string.IsNullOrWhiteSpace(request.RepositoryId))
                    return Results.BadRequest(new { error = "Repository ID cannot be empty" });

                var success = await recommendationService.MarkAsDislikedAsync(request, cancellationToken);
                return Results.Ok(new DislikeResponse
                {
                    Success = success,
                    ErrorMessage = success ? null : "Marking failed"
                });
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("MarkAsDisliked")
        .WithSummary("Mark repository as not interested")
        .Produces<DislikeResponse>(200)
        .Produces(400)
        .Produces(500);

        // Remove "not interested" mark
        group.MapDelete("/dislike/{repositoryId}", async (
            string repositoryId,
            [FromQuery] string userId,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return Results.BadRequest(new { error = "User ID cannot be empty" });

                var success = await recommendationService.RemoveDislikeAsync(userId, repositoryId, cancellationToken);
                return success
                    ? Results.Ok(new { success = true })
                    : Results.Json(new { success = false, error = "Failed to remove mark" }, statusCode: StatusCodes.Status500InternalServerError);
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("RemoveDislike")
        .WithSummary("Remove not interested mark")
        .Produces(200)
        .Produces(400)
        .Produces(500);

        // Refresh user preference cache
        group.MapPost("/refresh-preference/{userId}", async (
            string userId,
            [FromServices] RecommendationService recommendationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                    return Results.BadRequest(new { error = "User ID cannot be empty" });

                await recommendationService.UpdateUserPreferenceCacheAsync(userId, cancellationToken);
                return Results.Ok(new { success = true, message = "User preference cache has been refreshed" });
            }
            catch (Exception ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .WithName("RefreshUserPreference")
        .WithSummary("Refresh user preference cache")
        .Produces(200)
        .Produces(400)
        .Produces(500);

        return app;
    }
}
