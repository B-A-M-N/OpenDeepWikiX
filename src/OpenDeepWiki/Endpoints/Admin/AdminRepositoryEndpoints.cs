using Microsoft.AspNetCore.Mvc;
using OpenDeepWiki.Models.Admin;
using OpenDeepWiki.Services.Admin;

namespace OpenDeepWiki.Endpoints.Admin;

/// <summary>
/// Management end repository management endpoint
/// </summary>
public static class AdminRepositoryEndpoints
{
    public static RouteGroupBuilder MapAdminRepositoryEndpoints(this RouteGroupBuilder group)
    {
        var repoGroup = group.MapGroup("/repositories")
            .WithTags("Management end / Admin side-Repository management");

        // Get repository list（Pagination）
        repoGroup.MapGet("/", async (
            [FromQuery] int page,
            [FromQuery] int pageSize,
            [FromQuery] string? search,
            [FromQuery] int? status,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;
            var result = await repositoryService.GetRepositoriesAsync(page, pageSize, search, status);
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminGetRepositories")
        .WithSummary("Get repository list");

        // Get repository details
        repoGroup.MapGet("/{id}", async (
            string id,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.GetRepositoryByIdAsync(id);
            if (result == null)
                return Results.NotFound(new { success = false, message = "Repository not found" });
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminGetRepository")
        .WithSummary("Get repository details");

        // Get repository depth management information（Branch、Language、Incremental task）
        repoGroup.MapGet("/{id}/management", async (
            string id,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.GetRepositoryManagementAsync(id);
            if (result == null)
                return Results.NotFound(new { success = false, message = "Repository not found" });
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminGetRepositoryManagement")
        .WithSummary("Get repository depth management information");

        // Update repository
        repoGroup.MapPut("/{id}", async (
            string id,
            [FromBody] UpdateRepositoryRequest request,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.UpdateRepositoryAsync(id, request);
            if (!result)
                return Results.NotFound(new { success = false, message = "Repository not found" });
            return Results.Ok(new { success = true, message = "Update successful" });
        })
        .WithName("AdminUpdateRepository")
        .WithSummary("Update repository");

        // Delete repository
        repoGroup.MapDelete("/{id}", async (
            string id,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.DeleteRepositoryAsync(id);
            if (!result)
                return Results.NotFound(new { success = false, message = "Repository not found" });
            return Results.Ok(new { success = true, message = "Deleted successfully" });
        })
        .WithName("AdminDeleteRepository")
        .WithSummary("Delete repository");

        // Update repository status
        repoGroup.MapPut("/{id}/status", async (
            string id,
            [FromBody] UpdateStatusRequest request,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.UpdateRepositoryStatusAsync(id, request.Status);
            if (!result)
                return Results.NotFound(new { success = false, message = "Repository not found" });
            return Results.Ok(new { success = true, message = "Status updated successfully" });
        })
        .WithName("AdminUpdateRepositoryStatus")
        .WithSummary("Update repository status");

        // Synchronize single repository statistics
        repoGroup.MapPost("/{id}/sync-stats", async (
            string id,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.SyncRepositoryStatsAsync(id);
            return Results.Ok(new { success = result.Success, message = result.Message, data = result });
        })
        .WithName("AdminSyncRepositoryStats")
        .WithSummary("Synchronize repository statistics");

        // Triggered full repository regeneration
        repoGroup.MapPost("/{id}/regenerate", async (
            string id,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.RegenerateRepositoryAsync(id);
            return Results.Ok(new { success = result.Success, message = result.Message, data = result });
        })
        .WithName("AdminRegenerateRepository")
        .WithSummary("Triggered full repository regeneration");

        // Triggered specific document regeneration
        repoGroup.MapPost("/{id}/documents/regenerate", async (
            string id,
            [FromBody] RegenerateRepositoryDocumentRequest request,
            [FromServices] IAdminRepositoryService repositoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await repositoryService.RegenerateDocumentAsync(id, request, cancellationToken);
            return Results.Ok(new { success = result.Success, message = result.Message, data = result });
        })
        .WithName("AdminRegenerateRepositoryDocument")
        .WithSummary("Triggered specific document regeneration");

        // Manually update specified document content
        repoGroup.MapPut("/{id}/documents/content", async (
            string id,
            [FromBody] UpdateRepositoryDocumentContentRequest request,
            [FromServices] IAdminRepositoryService repositoryService,
            CancellationToken cancellationToken) =>
        {
            var result = await repositoryService.UpdateDocumentContentAsync(id, request, cancellationToken);
            return Results.Ok(new { success = result.Success, message = result.Message, data = result });
        })
        .WithName("AdminUpdateRepositoryDocumentContent")
        .WithSummary("Manually update specified document content");

        // Batch sync repository statistics
        repoGroup.MapPost("/batch/sync-stats", async (
            [FromBody] BatchOperationRequest request,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.BatchSyncRepositoryStatsAsync(request.Ids);
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminBatchSyncRepositoryStats")
        .WithSummary("Batch sync repository statistics");

        // Batch delete repositories
        repoGroup.MapPost("/batch/delete", async (
            [FromBody] BatchOperationRequest request,
            [FromServices] IAdminRepositoryService repositoryService) =>
        {
            var result = await repositoryService.BatchDeleteRepositoriesAsync(request.Ids);
            return Results.Ok(new { success = true, data = result });
        })
        .WithName("AdminBatchDeleteRepositories")
        .WithSummary("Batch delete repositories");

        // === Blast Radius & Dependency Analysis ===

        // Find all files that reference a given file, class, or symbol
        repoGroup.MapGet("/{id}/blast-radius/find-references", async (
            string id,
            [FromQuery] string target,
            [FromQuery] int maxResults,
            [FromServices] IBlastRadiusService blastRadiusService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(target))
                return Results.BadRequest(new { success = false, message = "Target is required" });
            var result = await blastRadiusService.FindReferencesAsync(id, target, maxResults > 0 ? maxResults : 50, cancellationToken);
            return Results.Ok(new { success = result.Success, message = result.ErrorMessage, data = result });
        })
        .WithName("AdminFindReferences")
        .WithSummary("Find references to specified file/Class / Category/All files with symbols");

        // Get dependencies of a specific file
        repoGroup.MapGet("/{id}/blast-radius/file-dependencies", async (
            string id,
            [FromQuery] string filePath,
            [FromServices] IBlastRadiusService blastRadiusService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return Results.BadRequest(new { success = false, message = "File path is required" });
            var result = await blastRadiusService.GetFileDependenciesAsync(id, filePath, cancellationToken);
            return Results.Ok(new { success = result.Success, message = result.ErrorMessage, data = result });
        })
        .WithName("AdminGetFileDependencies")
        .WithSummary("Get dependencies of the specified file");

        // Compute blast radius for a changed file
        repoGroup.MapGet("/{id}/blast-radius/analyze", async (
            string id,
            [FromQuery] string filePath,
            [FromQuery] int maxDepth,
            [FromQuery] int maxResults,
            [FromServices] IBlastRadiusService blastRadiusService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return Results.BadRequest(new { success = false, message = "File path is required" });
            var result = await blastRadiusService.GetBlastRadiusAsync(
                id, filePath, maxDepth > 0 ? maxDepth : 3, maxResults > 0 ? maxResults : 100, cancellationToken);
            return Results.Ok(new { success = result.Success, message = result.ErrorMessage, data = result });
        })
        .WithName("AdminGetBlastRadius")
        .WithSummary("Calculate impact range of changed files（Impact analysis）");

        return group;
    }
}
