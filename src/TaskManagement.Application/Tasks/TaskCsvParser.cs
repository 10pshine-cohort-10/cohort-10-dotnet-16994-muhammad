using System.Globalization;
using System.Text;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public static class TaskCsvParser
{
    public static IReadOnlyList<string[]> ReadRows(string csv)
    {
        var rows = new List<string[]>();
        using var reader = new StringReader(csv);
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        while (true)
        {
            var next = reader.Read();
            if (next == -1)
            {
                if (inQuotes)
                {
                    throw new FormatException("CSV has an unclosed quote.");
                }

                if (current.Length > 0 || fields.Count > 0)
                {
                    fields.Add(current.ToString());
                    AddRowIfNotBlank(rows, fields);
                }

                break;
            }

            var ch = (char)next;
            if (inQuotes)
            {
                if (ch == '"')
                {
                    var peek = reader.Peek();
                    if (peek == '"')
                    {
                        reader.Read();
                        current.Append('"');
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    fields.Add(current.ToString());
                    current.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    fields.Add(current.ToString());
                    AddRowIfNotBlank(rows, fields);
                    fields = [];
                    current.Clear();
                    break;
                default:
                    current.Append(ch);
                    break;
            }
        }

        return rows;
    }

    private static void AddRowIfNotBlank(List<string[]> rows, List<string> fields)
    {
        if (fields.All(string.IsNullOrWhiteSpace))
        {
            return;
        }

        rows.Add(fields.ToArray());
    }

    public static bool TryParseStatus(string value, out DomainTaskStatus status)
    {
        switch (value.Trim())
        {
            case "Pending":
                status = DomainTaskStatus.Pending;
                return true;
            case "In progress":
                status = DomainTaskStatus.InProgress;
                return true;
            case "Completed":
                status = DomainTaskStatus.Completed;
                return true;
            default:
                status = default;
                return false;
        }
    }

    public static bool TryParsePriority(string value, out TaskPriority priority)
    {
        switch (value.Trim())
        {
            case "Low":
                priority = TaskPriority.Low;
                return true;
            case "Medium":
                priority = TaskPriority.Medium;
                return true;
            case "High":
                priority = TaskPriority.High;
                return true;
            default:
                priority = default;
                return false;
        }
    }

    public static bool TryParseDueDate(string value, out DateTime? dueDate, out string? error)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            dueDate = null;
            error = null;
            return true;
        }

        if (DateTime.TryParseExact(
                trimmed,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            dueDate = parsed;
            error = null;
            return true;
        }

        dueDate = null;
        error = "Due date must be yyyy-MM-dd or empty.";
        return false;
    }
}
