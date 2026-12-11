namespace TaskManagement.Application.Tasks;

public interface ICountTasksService
{
    Task<TaskStatusCounts> CountAsync(CancellationToken cancellationToken = default);
}
