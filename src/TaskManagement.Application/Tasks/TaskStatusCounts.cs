namespace TaskManagement.Application.Tasks;

public sealed record TaskStatusCounts(
    int Pending,
    int InProgress,
    int Completed);
