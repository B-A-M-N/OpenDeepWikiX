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

        return app;
    }
}
