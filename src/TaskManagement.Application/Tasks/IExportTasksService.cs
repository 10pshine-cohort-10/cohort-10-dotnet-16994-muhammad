namespace TaskManagement.Application.Tasks;

public interface IExportTasksService
{
    Task<ExportTasksResult> ExportAsync(
        ExportTasksQuery query,
        CancellationToken cancellationToken = default);
}
