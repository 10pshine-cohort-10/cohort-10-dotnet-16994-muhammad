namespace TaskManagement.Application.Tasks;

public interface IImportTasksService
{
    Task<ImportTasksResult> ImportAsync(
        Stream csvStream,
        CancellationToken cancellationToken = default);
}
