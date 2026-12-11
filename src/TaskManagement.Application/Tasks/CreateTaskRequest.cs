using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    Guid CategoryId,
    Guid AssigneeId,
    string? Description = null,
    DateTime? DueDate = null,
    DomainTaskStatus? Status = null,
    TaskPriority? Priority = null);
