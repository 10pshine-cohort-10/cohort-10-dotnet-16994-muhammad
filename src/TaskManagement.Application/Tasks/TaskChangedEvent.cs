namespace TaskManagement.Application.Tasks;

public static class TaskChangeTypes
{
    public const string Upserted = "upserted";
    public const string Removed = "removed";
}

public sealed record TaskChangedEvent(
    string ChangeType,
    Guid TaskId,
    TaskSummary? Task);
