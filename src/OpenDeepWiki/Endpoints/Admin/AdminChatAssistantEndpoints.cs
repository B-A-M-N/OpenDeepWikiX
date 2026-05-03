using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Models.Admin;
using OpenDeepWiki.Services.Admin;

namespace OpenDeepWiki.Endpoints.Admin;

/// <summary>
/// Management end conversation assistant configuration endpoint
/// </summary>
public static class AdminChatAssistantEndpoints
{
    public static RouteGroupBuilder MapAdminChatAssistantEndpoints(this RouteGroupBuilder group)
    {
        var chatAssistantGroup = group.MapGroup("/chat-assistant")
            .WithTags("Management end / Admin side-Chat assistant configuration");

        // Get conversation assistant configuration（Includes options list）
        chatAssistantGroup.MapGet("/config", async (
            [FromServices] IAdminChatAssistantService chatAssistantService) =>
        {
            var result = await chatAssistantService.GetConfigWithOptionsAsync();
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminGetChatAssistantConfig")
        .WithSummary("Get conversation assistant configuration")
        .WithDescription("Get conversation assistant configuration，Includes optional models、MCPAndSkillList");

        // Update chat assistant configuration
        chatAssistantGroup.MapPut("/config", async (
            [FromBody] UpdateChatAssistantConfigRequest request,
            [FromServices] IAdminChatAssistantService chatAssistantService) =>
        {
            var result = await chatAssistantService.UpdateConfigAsync(request);
            return Results.Ok(new { success = true, data = result, message = "Configuration updated successfully" });
        })
        .WithName("AdminUpdateChatAssistantConfig")
        .WithSummary("Update chat assistant configuration")
        .WithDescription("Update chat assistant enable status、Available models、MCPAndSkillConfiguration");

        return group;
    }
}
