namespace TaskManagement.Application.Tasks;

public static class TaskCsvLimits
{
    public const int MaxImportBytes = 2 * 1024 * 1024;

    public const int MaxExportRows = 10_000;

    public const int MaxImportRows = MaxExportRows;
}
