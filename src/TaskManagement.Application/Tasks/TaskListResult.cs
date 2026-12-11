namespace TaskManagement.Application.Tasks;

public sealed record TaskListResult(
    IReadOnlyList<TaskSummary> Items,
    int Page,
    int PageSize,
    int TotalCount);
