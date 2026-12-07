namespace TaskManagement.Application.Tasks;

public sealed record ExportTasksResult(
    byte[] Content,
    string ContentType,
    string FileName);
