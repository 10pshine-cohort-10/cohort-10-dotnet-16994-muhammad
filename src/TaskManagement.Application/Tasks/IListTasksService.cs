namespace TaskManagement.Application.Tasks;

public interface IListTasksService
{
    Task<TaskListResult> ListAsync(int page = 1, CancellationToken cancellationToken = default);
}
