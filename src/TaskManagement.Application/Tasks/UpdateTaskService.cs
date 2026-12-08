using Microsoft.Extensions.Logging;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;

namespace TaskManagement.Application.Tasks;

public sealed class UpdateTaskService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskAccessPolicy taskAccessPolicy,
    IUserDirectory userDirectory,
    ICategoryReadService categoryReadService,
    ITaskRepository taskRepository,
    ITaskChangePublisher taskChangePublisher,
    ILogger<UpdateTaskService> logger) : IUpdateTaskService
{
    public async Task<TaskSummary> UpdateAsync(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var actorId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var task = await taskRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (task is null || !taskAccessPolicy.CanAccess(task.AssigneeId))
        {
            throw new NotFoundException();
        }

        var title = request.Title?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(title))
        {
            errors["Title"] = ["Title is required."];
        }
        else if (title.Length > 200)
        {
            errors["Title"] = ["Title must be 200 characters or fewer."];
        }

        if (request.CategoryId == Guid.Empty)
        {
            errors["CategoryId"] = ["Category is required."];
        }

        if (request.AssigneeId == Guid.Empty)
        {
            errors["AssigneeId"] = ["Assignee is required."];
        }

        if (!Enum.IsDefined(request.Status))
        {
            errors["Status"] = ["Status is invalid."];
        }

        if (!Enum.IsDefined(request.Priority))
        {
            errors["Priority"] = ["Priority is invalid."];
        }

        if (description is { Length: > 4000 })
        {
            errors["Description"] = ["Description must be 4000 characters or fewer."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        if (!await categoryReadService.ExistsAsync(request.CategoryId, cancellationToken))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["CategoryId"] = ["Category was not found."]
            });
        }

        var previousAssigneeId = task.AssigneeId;
        var assigneeChanged = request.AssigneeId != previousAssigneeId;
        if (assigneeChanged)
        {
            if (!currentUserAccessor.IsInRole(RoleNames.Admin))
            {
                throw new ForbiddenException();
            }

            if (!taskAccessPolicy.CanAssignTo(request.AssigneeId))
            {
                throw new ForbiddenException();
            }
        }

        var assignee = await userDirectory.GetByIdAsync(request.AssigneeId, cancellationToken);
        if (assignee is null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["AssigneeId"] = ["Assignee was not found."]
            });
        }

        task.Title = title;
        task.Description = description;
        task.DueDate = request.DueDate;
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.CategoryId = request.CategoryId;
        task.AssigneeId = request.AssigneeId;
        task.UpdatedAt = DateTime.UtcNow;

        await taskRepository.SaveChangesAsync(cancellationToken);

        var summary = new TaskSummary(
            task.Id,
            task.Title,
            task.Description,
            task.DueDate,
            task.Status,
            task.Priority,
            task.CategoryId,
            task.AssigneeId,
            task.CreatorId,
            task.CreatedAt,
            task.UpdatedAt);

        if (assigneeChanged)
        {
            await taskChangePublisher.PublishRemovedAsync(
                task.Id,
                previousAssigneeId,
                cancellationToken);
        }

        await taskChangePublisher.PublishUpsertedAsync(summary, cancellationToken);

        logger.LogInformation(
            "Task updated {TaskId} by {ActorId} assigned to {AssigneeId}",
            task.Id,
            actorId,
            task.AssigneeId);

        return summary;
    }
}
