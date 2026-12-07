namespace TaskManagement.Application.Tasks;

public interface IUpdateTaskService
{
    Task<TaskSummary> UpdateAsync(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default);
}
