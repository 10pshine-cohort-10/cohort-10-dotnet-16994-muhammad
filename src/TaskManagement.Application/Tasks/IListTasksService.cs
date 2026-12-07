namespace TaskManagement.Application.Tasks;

public interface IListTasksService
{
    Task<TaskListResult> ListAsync(
        ListTasksQuery query,
        CancellationToken cancellationToken = default);
}
