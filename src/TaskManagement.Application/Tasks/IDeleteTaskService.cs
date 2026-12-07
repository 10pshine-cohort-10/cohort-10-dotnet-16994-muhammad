namespace TaskManagement.Application.Tasks;

public interface IDeleteTaskService
{
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
