namespace TaskManagement.Application.Tasks;

public interface ITaskChangePublisher
{
    Task PublishUpsertedAsync(TaskSummary task, CancellationToken cancellationToken = default);

    Task PublishRemovedAsync(
        Guid taskId,
        Guid audienceAssigneeId,
        CancellationToken cancellationToken = default);
}
