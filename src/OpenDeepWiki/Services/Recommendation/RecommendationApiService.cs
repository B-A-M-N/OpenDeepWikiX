using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OpenDeepWiki.Models.Recommendation;

namespace OpenDeepWiki.Services.Recommendation;

/// <summary>
/// Recommendation API service
/// </summary>
// MiniApi disabled - routes now mapped manually in RecommendationEndpoints.cs
// [MiniApi(Route = "/api/v1/recommendations")]
// [Tags("Recommendation")]
public class RecommendationApiService(RecommendationService recommendationService, ILogger<RecommendationApiService> logger)
{
    /// <summary>
    /// Gets a list of recommended repositories
    /// </summary>
    [HttpGet]
    public async Task<IResult> GetRecommendationsAsync(
        [FromQuery] string? userId,
        [FromQuery] string? strategy,
        [FromQuery] string? language,
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (limit < 1) limit = 20;
            if (limit > 100) limit = 100;

            var request = new RecommendationRequest
            {
                UserId = userId,
                Limit = limit,
                Strategy = strategy ?? "default",
                LanguageFilter = language
            };

            var result = await recommendationService.GetRecommendationsAsync(request, cancellationToken);
            return Results.Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get recommendations");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Gets popular repositories
    /// </summary>
    [HttpGet("/popular")]
    public async Task<IResult> GetPopularReposAsync(
        [FromQuery] string? language,
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (limit < 1) limit = 20;
            if (limit > 100) limit = 100;

            var request = new RecommendationRequest
            {
                UserId = null,
                Limit = limit,
                Strategy = "popular",
                LanguageFilter = language
            };

            var result = await recommendationService.GetRecommendationsAsync(request, cancellationToken);
            return Results.Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get popular repos");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Gets the list of available programming languages
    /// </summary>
    [HttpGet("/languages")]
    public async Task<IResult> GetAvailableLanguagesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await recommendationService.GetAvailableLanguagesAsync(cancellationToken);
            return Results.Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get available languages");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Records user activity
    /// </summary>
    [HttpPost("/activity")]
    public async Task<IResult> RecordActivityAsync(
        [FromBody] RecordActivityRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.UserId))
            {
                return Results.BadRequest(new { error = "User ID cannot be empty" });
            }

            if (string.IsNullOrWhiteSpace(request.ActivityType))
            {
                return Results.BadRequest(new { error = "Activity type cannot be empty" });
            }

            var success = await recommendationService.RecordActivityAsync(request, cancellationToken);

            return Results.Ok(new RecordActivityResponse
            {
                Success = success,
                ErrorMessage = success ? null : "Failed to record activity"
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to record activity");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }


    /// <summary>
    /// Marks a repository as not interested
    /// </summary>
    [HttpPost("/dislike")]
    public async Task<IResult> MarkAsDislikedAsync(
        [FromBody] DislikeRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.UserId))
            {
                return Results.BadRequest(new { error = "User ID cannot be empty" });
            }

            if (string.IsNullOrWhiteSpace(request.RepositoryId))
            {
                return Results.BadRequest(new { error = "Repository ID cannot be empty" });
            }

            var success = await recommendationService.MarkAsDislikedAsync(request, cancellationToken);

            return Results.Ok(new DislikeResponse
            {
                Success = success,
                ErrorMessage = success ? null : "Marking failed"
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to mark as disliked");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Removes \"not interested\" mark
    /// </summary>
    [HttpDelete("/dislike/{repositoryId}")]
    public async Task<IResult> RemoveDislikeAsync(
        string repositoryId,
        [FromQuery] string userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.BadRequest(new { error = "User ID cannot be empty" });
            }

            var success = await recommendationService.RemoveDislikeAsync(userId, repositoryId, cancellationToken);

            return success
                ? Results.Ok(new { success = true })
                : Results.Json(new { success = false, error = "Failed to remove mark" }, statusCode: StatusCodes.Status500InternalServerError);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to remove dislike");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Refreshes user preference cache
    /// </summary>
    [HttpPost("/refresh-preference/{userId}")]
    public async Task<IResult> RefreshUserPreferenceAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.BadRequest(new { error = "User ID cannot be empty" });
            }

            await recommendationService.UpdateUserPreferenceCacheAsync(userId, cancellationToken);

            return Results.Ok(new { success = true, message = "User preference cache has been refreshed" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to refresh user preference");
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
