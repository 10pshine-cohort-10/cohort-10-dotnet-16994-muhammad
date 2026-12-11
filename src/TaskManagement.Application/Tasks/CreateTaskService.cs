using Microsoft.Extensions.Logging;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed class CreateTaskService(
    ICurrentUserAccessor currentUserAccessor,
    ITaskAccessPolicy taskAccessPolicy,
    IUserDirectory userDirectory,
    ICategoryReadService categoryReadService,
    ITaskRepository taskRepository,
    ITaskChangePublisher taskChangePublisher,
    ILogger<CreateTaskService> logger) : ICreateTaskService
{
    public async Task<CreateTaskResult> CreateAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var creatorId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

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

        if (request.Status is { } status && !Enum.IsDefined(status))
        {
            errors["Status"] = ["Status is invalid."];
        }

        if (request.Priority is { } priority && !Enum.IsDefined(priority))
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

        // Authorize before existence lookup so non-admins cannot enumerate user IDs (400 vs 403).
        if (!taskAccessPolicy.CanAssignTo(request.AssigneeId))
        {
            throw new ForbiddenException();
        }

        var assignee = await userDirectory.GetByIdAsync(request.AssigneeId, cancellationToken);
        if (assignee is null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["AssigneeId"] = ["Assignee was not found."]
            });
        }

        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            DueDate = request.DueDate,
            Status = request.Status ?? DomainTaskStatus.Pending,
            Priority = request.Priority ?? TaskPriority.Medium,
            CategoryId = request.CategoryId,
            AssigneeId = request.AssigneeId,
            CreatorId = creatorId,
            CreatedAt = now,
            UpdatedAt = now,
            IsActive = true,
            DeletedAt = null
        };

        await taskRepository.AddAsync(task, cancellationToken);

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

        await taskChangePublisher.PublishUpsertedAsync(summary, cancellationToken);

        logger.LogInformation(
            "Task created {TaskId} by {CreatorId} assigned to {AssigneeId}",
            task.Id,
            task.CreatorId,
            task.AssigneeId);

        return new CreateTaskResult(
            summary.Id,
            summary.Title,
            summary.Description,
            summary.DueDate,
            summary.Status,
            summary.Priority,
            summary.CategoryId,
            summary.AssigneeId,
            summary.CreatorId,
            summary.CreatedAt,
            summary.UpdatedAt);
    }
}
