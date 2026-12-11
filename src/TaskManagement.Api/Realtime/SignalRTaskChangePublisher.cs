using Microsoft.AspNetCore.SignalR;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Api.Realtime;

public sealed class SignalRTaskChangePublisher(
    IHubContext<TasksHub> hubContext) : ITaskChangePublisher
{
    public const string ClientMethodName = "taskChanged";

    public Task PublishUpsertedAsync(
        TaskSummary task,
        CancellationToken cancellationToken = default)
    {
        var payload = new TaskChangedEvent(TaskChangeTypes.Upserted, task.Id, task);
        var groups = new[]
        {
            TaskRealtimeGroups.ForUser(task.AssigneeId),
            TaskRealtimeGroups.Admins
        };

        return hubContext.Clients
            .Groups(groups)
            .SendAsync(ClientMethodName, payload, cancellationToken);
    }

    public Task PublishRemovedAsync(
        Guid taskId,
        Guid audienceAssigneeId,
        CancellationToken cancellationToken = default)
    {
        var payload = new TaskChangedEvent(TaskChangeTypes.Removed, taskId, null);
        var groups = new[]
        {
            TaskRealtimeGroups.ForUser(audienceAssigneeId),
            TaskRealtimeGroups.Admins
        };

        return hubContext.Clients
            .Groups(groups)
            .SendAsync(ClientMethodName, payload, cancellationToken);
    }
}
