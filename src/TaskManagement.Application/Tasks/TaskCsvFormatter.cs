using System.Globalization;
using System.Text;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public static class TaskCsvFormatter
{
    public const string Header =
        "title,description,status,priority,category,due date,assignee email";

    public const string ContentType = "text/csv";

    public const string FileName = "anjaam-tasks.csv";

    public static string FormatStatus(DomainTaskStatus status) =>
        status switch
        {
            DomainTaskStatus.Pending => "Pending",
            DomainTaskStatus.InProgress => "In progress",
            DomainTaskStatus.Completed => "Completed",
            _ => status.ToString()
        };

    public static string FormatPriority(TaskPriority priority) =>
        priority switch
        {
            TaskPriority.Low => "Low",
            TaskPriority.Medium => "Medium",
            TaskPriority.High => "High",
            _ => priority.ToString()
        };

    public static string FormatDueDate(DateTime? dueDate) =>
        dueDate is { } value
            ? value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;

    public static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        var significant = text.TrimStart(' ', '\t', '\r', '\n', '\u00A0');
        if (significant.Length > 0 && IsFormulaDangerous(significant[0]))
        {
            text = "'" + text;
        }

        if (text.Contains('"') || text.Contains(',') || text.Contains('\r') || text.Contains('\n'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }

    private static bool IsFormulaDangerous(char first) =>
        first is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n';

    public static string Build(
        IEnumerable<TaskItem> tasks,
        IReadOnlyDictionary<Guid, string> categoryNames,
        IReadOnlyDictionary<Guid, string> assigneeEmails)
    {
        var builder = new StringBuilder();
        builder.AppendLine(Header);

        foreach (var task in tasks)
        {
            var category = categoryNames.TryGetValue(task.CategoryId, out var categoryName)
                ? categoryName
                : string.Empty;
            var email = assigneeEmails.TryGetValue(task.AssigneeId, out var assigneeEmail)
                ? assigneeEmail
                : string.Empty;

            builder.Append(Escape(task.Title));
            builder.Append(',');
            builder.Append(Escape(task.Description));
            builder.Append(',');
            builder.Append(Escape(FormatStatus(task.Status)));
            builder.Append(',');
            builder.Append(Escape(FormatPriority(task.Priority)));
            builder.Append(',');
            builder.Append(Escape(category));
            builder.Append(',');
            builder.Append(Escape(FormatDueDate(task.DueDate)));
            builder.Append(',');
            builder.Append(Escape(email));
            builder.AppendLine();
        }

        return builder.ToString();
    }
}
