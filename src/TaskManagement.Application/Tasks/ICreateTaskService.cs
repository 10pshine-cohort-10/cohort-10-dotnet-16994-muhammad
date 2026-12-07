namespace TaskManagement.Application.Tasks;

public interface ICreateTaskService
{
    Task<CreateTaskResult> CreateAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken = default);
}
