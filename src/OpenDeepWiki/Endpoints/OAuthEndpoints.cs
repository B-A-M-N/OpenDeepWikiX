using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Models.Auth;
using OpenDeepWiki.Services.OAuth;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// OAuth authentication related endpoints
/// </summary>
public static class OAuthEndpoints
{
    public static IEndpointRouteBuilder MapOAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/oauth")
            .WithTags("OAuth Authentication")
            .WithOpenApi();

        // Get OAuth Authorize URL
        group.MapGet("/{provider}/authorize", async (
            [FromRoute] string provider,
            [FromQuery] string? state,
            [FromServices] IOAuthService oauthService) =>
        {
            try
            {
                var authUrl = await oauthService.GetAuthorizationUrlAsync(provider, state);
                return Results.Ok(new { success = true, data = new { authorizationUrl = authUrl } });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        })
        .WithName("GetOAuthAuthorizationUrl")
        .WithSummary("Get OAuth Authorize URL")
        .WithDescription("Supported providers: github, gitee")
        .Produces<object>(200)
        .Produces(400);

        // OAuthCallback processing
        group.MapGet("/{provider}/callback", async (
            [FromRoute] string provider,
            [FromQuery] string code,
            [FromQuery] string? state,
            [FromQuery] string? returnUrl,
            [FromServices] IConfiguration configuration,
            [FromServices] IOAuthService oauthService) =>
        {
            try
            {
                var response = await oauthService.HandleCallbackAsync(provider, code, state);

                // Determine frontend URL for redirect after OAuth callback
                // IMPORTANT: This must be the browser-accessible frontend URL, not the backend URL
                var frontendUrl = configuration["FRONTEND_URL"]?.TrimEnd('/')
                    ?? "http://localhost:3002";

                // Build callback URL with token in fragment (not query - more secure)
                var separator = returnUrl?.Contains('?') == true ? '&' : '?';
                var redirectUrl = $"{frontendUrl}{returnUrl}{separator}token={Uri.EscapeDataString(response.AccessToken)}&expiresIn={response.ExpiresIn}";

                return Results.Redirect(redirectUrl);
            }
            catch (InvalidOperationException ex)
            {
                var frontendUrl = configuration["FRONTEND_URL"]?.TrimEnd('/') ?? "http://localhost:3002";
                return Results.Redirect($"{frontendUrl}/auth?error={Uri.EscapeDataString(ex.Message)}");
            }
            catch (Exception ex)
            {
                var frontendUrl = configuration["FRONTEND_URL"]?.TrimEnd('/') ?? "http://localhost:3002";
                return Results.Redirect($"{frontendUrl}/auth?error={Uri.EscapeDataString(ex.Message)}");
            }
        })
        .WithName("OAuthCallback")
        .WithSummary("OAuth Callback processing")
        .WithDescription("OAuth provider calls back this endpoint to complete the authorization process")
        .Produces<LoginResponse>(200)
        .Produces(400);

        // GitHub Login shortcut
        group.MapGet("/github/login", async (
            [FromQuery] string? state,
            [FromServices] IOAuthService oauthService) =>
        {
            try
            {
                var authUrl = await oauthService.GetAuthorizationUrlAsync("github", state);
                return Results.Redirect(authUrl);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        })
        .WithName("GitHubLogin")
        .WithSummary("GitHub Login")
        .ExcludeFromDescription();

        // Gitee Login shortcut
        group.MapGet("/gitee/login", async (
            [FromQuery] string? state,
            [FromServices] IOAuthService oauthService) =>
        {
            try
            {
                var authUrl = await oauthService.GetAuthorizationUrlAsync("gitee", state);
                return Results.Redirect(authUrl);
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        })
        .WithName("GiteeLogin")
        .WithSummary("Gitee Login")
        .ExcludeFromDescription();

        return app;
    }
}
