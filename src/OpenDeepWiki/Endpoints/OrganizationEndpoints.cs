using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Services.Organizations;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// Organization endpoint
/// </summary>
public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/organizations")
            .RequireAuthorization()
            .WithTags("Organization");

        // Get department list for current user
        group.MapGet("/my-departments", async (
            ClaimsPrincipal user,
            [FromServices] IOrganizationService orgService) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Results.Unauthorized();

            var result = await orgService.GetUserDepartmentsAsync(userId);
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("GetMyDepartments")
        .WithSummary("Get department list for current user");

        // Get repository list under current user's department
        group.MapGet("/my-repositories", async (
            ClaimsPrincipal user,
            [FromServices] IOrganizationService orgService) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Results.Unauthorized();

            var result = await orgService.GetDepartmentRepositoriesAsync(userId);
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("GetMyDepartmentRepositories")
        .WithSummary("Get repository list under current user's department");

        return app;
    }
}
