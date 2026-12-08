namespace TaskManagement.Application.Tasks;

public static class TaskRealtimeGroups
{
    public const string Admins = "role:Admin";

    public static string ForUser(Guid userId) => $"user:{userId:D}";
}
