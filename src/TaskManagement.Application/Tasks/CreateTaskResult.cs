using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed record CreateTaskResult(
    Guid Id,
    string Title,
    string? Description,
    DateTime? DueDate,
    DomainTaskStatus Status,
    TaskPriority Priority,
    Guid CategoryId,
    Guid AssigneeId,
    Guid CreatorId,
    DateTime CreatedAt,
    DateTime UpdatedAt);
