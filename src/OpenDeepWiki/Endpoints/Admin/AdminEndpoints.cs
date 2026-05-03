namespace OpenDeepWiki.Endpoints.Admin;

/// <summary>
/// Management end endpoint registration
/// </summary>
public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var adminGroup = app.MapGroup("/api/admin")
            .RequireAuthorization("AdminOnly")
            .WithTags("Management end / Admin side");

        // Register endpoints for management modules
        adminGroup.MapAdminStatisticsEndpoints();
        adminGroup.MapAdminRepositoryEndpoints();
        adminGroup.MapAdminUserEndpoints();
        adminGroup.MapAdminRoleEndpoints();
        adminGroup.MapAdminDepartmentEndpoints();
        adminGroup.MapAdminToolsEndpoints();
        adminGroup.MapAdminSettingsEndpoints();
        adminGroup.MapAdminChatAssistantEndpoints();
        adminGroup.MapAdminMcpProviderEndpoints();
        adminGroup.MapAdminApiKeyEndpoints();

        return app;
    }
}
