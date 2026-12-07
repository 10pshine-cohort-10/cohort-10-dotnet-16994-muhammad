using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed record UpdateTaskRequest(
    string Title,
    Guid CategoryId,
    Guid AssigneeId,
    DomainTaskStatus Status,
    TaskPriority Priority,
    string? Description = null,
    DateTime? DueDate = null);
