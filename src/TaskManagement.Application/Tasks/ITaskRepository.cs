using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Tasks;

public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);
}
