using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed record ListTasksQuery(
    int Page = 1,
    string? Search = null,
    DomainTaskStatus? Status = null,
    TaskPriority? Priority = null,
    Guid? CategoryId = null,
    DateTime? DueDateFrom = null,
    DateTime? DueDateTo = null,
    Guid? AssigneeId = null);
