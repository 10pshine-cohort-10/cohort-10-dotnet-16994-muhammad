namespace TaskManagement.Application.Tasks;

public interface IGetTaskService
{
    Task<TaskSummary> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
