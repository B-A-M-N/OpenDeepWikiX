using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenDeepWiki.EFCore;
using OpenDeepWiki.Entities;
using OpenDeepWiki.Services.Repositories;

namespace OpenDeepWiki.Endpoints;

/// <summary>
/// Incremental update endpoint log class（Used for generic loggers）
/// </summary>
public class IncrementalUpdateEndpointsLogger { }

/// <summary>
/// Incremental update API Endpoint
/// Provide manual trigger for incremental updates、Function to query task status and retry failed tasks
/// </summary>
public static class IncrementalUpdateEndpoints
{
    /// <summary>
    /// Register all incremental update related endpoints
    /// </summary>
    public static IEndpointRouteBuilder MapIncrementalUpdateEndpoints(this IEndpointRouteBuilder app)
    {
        // Repository incremental update trigger endpoint
        var repoGroup = app.MapGroup("/api/v1/repositories")
            .WithTags("Incremental update");

        repoGroup.MapPost("/{repositoryId}/branches/{branchId}/incremental-update", TriggerIncrementalUpdateAsync)
            .WithName("TriggerIncrementalUpdate")
            .WithSummary("Manually trigger incremental update")
            .WithDescription("Create a high-priority incremental update task for the specified repository and branch");

        // Incremental update task management endpoint
        var taskGroup = app.MapGroup("/api/v1/incremental-updates")
            .WithTags("Incremental update task");

        taskGroup.MapGet("/{taskId}", GetTaskStatusAsync)
            .WithName("GetIncrementalUpdateTaskStatus")
            .WithSummary("Get task status")
            .WithDescription("Get detailed status of specified incremental update task");

        taskGroup.MapPost("/{taskId}/retry", RetryFailedTaskAsync)
            .WithName("RetryFailedIncrementalUpdateTask")
            .WithSummary("Retry failed task")
            .WithDescription("Retry a failed incremental update task");

        return app;
    }

    /// <summary>
    /// Manually trigger incremental update
    /// POST /api/v1/repositories/{repositoryId}/branches/{branchId}/incremental-update
    /// </summary>
    private static async Task<IResult> TriggerIncrementalUpdateAsync(
        string repositoryId,
        string branchId,
        [FromServices] IIncrementalUpdateService updateService,
        [FromServices] IContext context,
        [FromServices] ILogger<IncrementalUpdateEndpointsLogger> logger,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Manual incremental update requested. RepositoryId: {RepositoryId}, BranchId: {BranchId}",
            repositoryId, branchId);

        try
        {
            // Verify if repository exists
            var repository = await context.Repositories
                .FirstOrDefaultAsync(r => r.Id == repositoryId, cancellationToken);

            if (repository == null)
            {
                logger.LogWarning("Repository not found. RepositoryId: {RepositoryId}", repositoryId);
                return Results.NotFound(new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Repository not found",
                    ErrorCode = "REPOSITORY_NOT_FOUND"
                });
            }

            // Verify if branch exists
            var branch = await context.RepositoryBranches
                .FirstOrDefaultAsync(b => b.Id == branchId && b.RepositoryId == repositoryId, cancellationToken);

            if (branch == null)
            {
                logger.LogWarning("Branch not found. BranchId: {BranchId}", branchId);
                return Results.NotFound(new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Branch does not exist",
                    ErrorCode = "BRANCH_NOT_FOUND"
                });
            }

            // Triggered incremental update
            var taskId = await updateService.TriggerManualUpdateAsync(repositoryId, branchId, cancellationToken);

            // Get task status
            var task = await context.IncrementalUpdateTasks
                .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

            logger.LogInformation(
                "Incremental update task created/found. TaskId: {TaskId}, Status: {Status}",
                taskId, task?.Status);

            return Results.Ok(new TriggerIncrementalUpdateResponse
            {
                Success = true,
                TaskId = taskId,
                Status = task?.Status.ToString() ?? "Unknown",
                Message = task?.Status == IncrementalUpdateStatus.Processing
                    ? "Task is being processed"
                    : "Incremental update task created"
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to trigger incremental update. RepositoryId: {RepositoryId}, BranchId: {BranchId}",
                repositoryId, branchId);

            return Results.Json(
                new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Triggered incremental update failed",
                    ErrorCode = "TRIGGER_FAILED",
                    Details = ex.Message
                },
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }


    /// <summary>
    /// Get task status
    /// GET /api/v1/incremental-updates/{taskId}
    /// </summary>
    private static async Task<IResult> GetTaskStatusAsync(
        string taskId,
        [FromServices] IContext context,
        [FromServices] ILogger<IncrementalUpdateEndpointsLogger> logger,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Getting task status. TaskId: {TaskId}", taskId);

        try
        {
            var task = await context.IncrementalUpdateTasks
                .Include(t => t.Repository)
                .Include(t => t.Branch)
                .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

            if (task == null)
            {
                logger.LogWarning("Task not found. TaskId: {TaskId}", taskId);
                return Results.NotFound(new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Task does not exist",
                    ErrorCode = "TASK_NOT_FOUND"
                });
            }

            return Results.Ok(new IncrementalUpdateTaskResponse
            {
                Success = true,
                TaskId = task.Id,
                RepositoryId = task.RepositoryId,
                RepositoryName = task.Repository != null
                    ? $"{task.Repository.OrgName}/{task.Repository.RepoName}"
                    : null,
                BranchId = task.BranchId,
                BranchName = task.Branch?.BranchName,
                Status = task.Status.ToString(),
                Priority = task.Priority,
                IsManualTrigger = task.IsManualTrigger,
                PreviousCommitId = task.PreviousCommitId,
                TargetCommitId = task.TargetCommitId,
                RetryCount = task.RetryCount,
                ErrorMessage = task.ErrorMessage,
                CreatedAt = task.CreatedAt,
                StartedAt = task.StartedAt,
                CompletedAt = task.CompletedAt
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get task status. TaskId: {TaskId}", taskId);

            return Results.Json(
                new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Failed to get task status",
                    ErrorCode = "GET_STATUS_FAILED",
                    Details = ex.Message
                },
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// Retry failed task
    /// POST /api/v1/incremental-updates/{taskId}/retry
    /// </summary>
    private static async Task<IResult> RetryFailedTaskAsync(
        string taskId,
        [FromServices] IContext context,
        [FromServices] ILogger<IncrementalUpdateEndpointsLogger> logger,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Retry requested for task. TaskId: {TaskId}", taskId);

        try
        {
            var task = await context.IncrementalUpdateTasks
                .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

            if (task == null)
            {
                logger.LogWarning("Task not found. TaskId: {TaskId}", taskId);
                return Results.NotFound(new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Task does not exist",
                    ErrorCode = "TASK_NOT_FOUND"
                });
            }

            // Can only retry failed tasks
            if (task.Status != IncrementalUpdateStatus.Failed)
            {
                logger.LogWarning(
                    "Cannot retry task with status {Status}. TaskId: {TaskId}",
                    task.Status, taskId);

                return Results.BadRequest(new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = $"Can only retry failed tasks，Current Status: {task.Status}",
                    ErrorCode = "INVALID_TASK_STATUS"
                });
            }

            // Reset task status
            task.Status = IncrementalUpdateStatus.Pending;
            task.RetryCount++;
            task.ErrorMessage = null;
            task.StartedAt = null;
            task.CompletedAt = null;
            task.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Task reset for retry. TaskId: {TaskId}, RetryCount: {RetryCount}",
                taskId, task.RetryCount);

            return Results.Ok(new RetryTaskResponse
            {
                Success = true,
                TaskId = task.Id,
                Status = task.Status.ToString(),
                RetryCount = task.RetryCount,
                Message = "Task has been reset，Will be reprocessed at next polling"
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to retry task. TaskId: {TaskId}", taskId);

            return Results.Json(
                new IncrementalUpdateErrorResponse
                {
                    Success = false,
                    Error = "Retry task failed",
                    ErrorCode = "RETRY_FAILED",
                    Details = ex.Message
                },
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}


#region Response model

/// <summary>
/// Triggered incremental update response
/// </summary>
public class TriggerIncrementalUpdateResponse
{
    /// <summary>
    /// Whether it was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// TaskID
    /// </summary>
    public string TaskId { get; set; } = string.Empty;

    /// <summary>
    /// Task Status
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Message
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Incremental update task detail response
/// </summary>
public class IncrementalUpdateTaskResponse
{
    /// <summary>
    /// Whether it was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// TaskID
    /// </summary>
    public string TaskId { get; set; } = string.Empty;

    /// <summary>
    /// RepositoryID
    /// </summary>
    public string RepositoryId { get; set; } = string.Empty;

    /// <summary>
    /// Repository name (org/repo)
    /// </summary>
    public string? RepositoryName { get; set; }

    /// <summary>
    /// BranchID
    /// </summary>
    public string BranchId { get; set; } = string.Empty;

    /// <summary>
    /// Branch Name
    /// </summary>
    public string? BranchName { get; set; }

    /// <summary>
    /// Task Status
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Task Priority
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Whether it is manually triggered
    /// </summary>
    public bool IsManualTrigger { get; set; }

    /// <summary>
    /// Last processed Commit ID
    /// </summary>
    public string? PreviousCommitId { get; set; }

    /// <summary>
    /// Target / Goal Commit ID
    /// </summary>
    public string? TargetCommitId { get; set; }

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Error information
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Creation time
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Start processing time
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// Completion time
    /// </summary>
    public DateTime? CompletedAt { get; set; }
}

/// <summary>
/// Retry task response
/// </summary>
public class RetryTaskResponse
{
    /// <summary>
    /// Whether it was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// TaskID
    /// </summary>
    public string TaskId { get; set; } = string.Empty;

    /// <summary>
    /// Task Status
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Retry count
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Message
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Incremental update error response
/// </summary>
public class IncrementalUpdateErrorResponse
{
    /// <summary>
    /// Whether it was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error information
    /// </summary>
    public string Error { get; set; } = string.Empty;

    /// <summary>
    /// Error code
    /// </summary>
    public string ErrorCode { get; set; } = string.Empty;

    /// <summary>
    /// Detailed information
    /// </summary>
    public string? Details { get; set; }
}

#endregion
