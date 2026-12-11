using System.Text;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Auth;
using TaskManagement.Application.Categories;
using TaskManagement.Application.Exceptions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using DomainTaskStatus = TaskManagement.Domain.Enums.TaskStatus;

namespace TaskManagement.Application.Tasks;

public sealed class ImportTasksService(
    ICurrentUserAccessor currentUserAccessor,
    ICategoryReadService categoryReadService,
    IUserDirectory userDirectory,
    ITaskRepository taskRepository,
    ITaskChangePublisher taskChangePublisher,
    ILogger<ImportTasksService> logger) : IImportTasksService
{
    public async Task<ImportTasksResult> ImportAsync(
        Stream csvStream,
        CancellationToken cancellationToken = default)
    {
        var creatorId = currentUserAccessor.UserId
            ?? throw new UnauthorizedException();

        var isAdmin = currentUserAccessor.IsInRole(RoleNames.Admin);

        string csv;
        try
        {
            csv = await ReadUtf8LimitedAsync(csvStream, TaskCsvLimits.MaxImportBytes, cancellationToken);
        }
        catch (InvalidDataException)
        {
            logger.LogInformation("Task CSV import failed for {UserId}: file too large", creatorId);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"CSV file must be {TaskCsvLimits.MaxImportBytes / (1024 * 1024)} MB or smaller."]
            });
        }

        if (string.IsNullOrWhiteSpace(csv))
        {
            logger.LogInformation("Task CSV import failed for {UserId}: empty file", creatorId);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = ["CSV file is empty."]
            });
        }

        IReadOnlyList<string[]> rows;
        try
        {
            rows = TaskCsvParser.ReadRows(csv);
        }
        catch (FormatException ex)
        {
            logger.LogInformation("Task CSV import failed for {UserId}: {Reason}", creatorId, ex.Message);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = [ex.Message]
            });
        }

        if (rows.Count == 0)
        {
            logger.LogInformation("Task CSV import failed for {UserId}: empty file", creatorId);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = ["CSV file is empty."]
            });
        }

        var header = string.Join(',', rows[0].Select(field => field.Trim()));
        if (!string.Equals(header, TaskCsvFormatter.Header, StringComparison.Ordinal))
        {
            logger.LogInformation("Task CSV import failed for {UserId}: invalid header", creatorId);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = [$"CSV header must be exactly: {TaskCsvFormatter.Header}"]
            });
        }

        if (rows.Count == 1)
        {
            logger.LogInformation("Task CSV import failed for {UserId}: no data rows", creatorId);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] = ["CSV file has no data rows."]
            });
        }

        var dataRowCount = rows.Count - 1;
        if (dataRowCount > TaskCsvLimits.MaxImportRows)
        {
            logger.LogInformation(
                "Task CSV import failed for {UserId}: {DataRowCount} rows exceeds limit",
                creatorId,
                dataRowCount);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["File"] =
                [
                    $"CSV import is limited to {TaskCsvLimits.MaxImportRows} data rows. Split the file and try again."
                ]
            });
        }

        var categories = await categoryReadService.GetAllAsync(cancellationToken);
        var categoryByName = categories.ToDictionary(
            category => category.Name,
            category => category.Id,
            StringComparer.OrdinalIgnoreCase);

        Dictionary<string, AccountSummary>? accountByEmail = null;
        string? callerEmail = null;
        if (isAdmin)
        {
            var accounts = await userDirectory.ListAccountsAsync(cancellationToken);
            accountByEmail = accounts.ToDictionary(
                account => account.Email,
                account => account,
                StringComparer.OrdinalIgnoreCase);
        }
        else
        {
            var profile = await userDirectory.GetByIdAsync(creatorId, cancellationToken)
                ?? throw new UnauthorizedException();
            callerEmail = profile.Email;
        }

        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var pending = new List<TaskItem>();
        var now = DateTime.UtcNow;

        for (var index = 1; index < rows.Count; index++)
        {
            var rowNumber = index;
            var fields = rows[index];
            var rowKey = $"Row{rowNumber}";
            var rowErrors = new List<string>();

            if (fields.Length != 7)
            {
                rowErrors.Add("Row must have exactly 7 columns.");
                errors[rowKey] = rowErrors.ToArray();
                continue;
            }

            var title = fields[0].Trim();
            var descriptionRaw = fields[1].Trim();
            var statusRaw = fields[2].Trim();
            var priorityRaw = fields[3].Trim();
            var categoryRaw = fields[4].Trim();
            var dueDateRaw = fields[5].Trim();
            var assigneeEmail = fields[6].Trim();

            string? description = string.IsNullOrWhiteSpace(descriptionRaw) ? null : descriptionRaw;

            if (string.IsNullOrWhiteSpace(title))
            {
                rowErrors.Add("Title is required.");
            }
            else if (title.Length > 200)
            {
                rowErrors.Add("Title must be 200 characters or fewer.");
            }

            if (description is { Length: > 4000 })
            {
                rowErrors.Add("Description must be 4000 characters or fewer.");
            }

            DomainTaskStatus status = default;
            if (string.IsNullOrWhiteSpace(statusRaw))
            {
                rowErrors.Add("Status is required.");
            }
            else if (!TaskCsvParser.TryParseStatus(statusRaw, out status))
            {
                rowErrors.Add("Status must be Pending, In progress, or Completed.");
            }

            TaskPriority priority = default;
            if (string.IsNullOrWhiteSpace(priorityRaw))
            {
                rowErrors.Add("Priority is required.");
            }
            else if (!TaskCsvParser.TryParsePriority(priorityRaw, out priority))
            {
                rowErrors.Add("Priority must be Low, Medium, or High.");
            }

            Guid categoryId = default;
            if (string.IsNullOrWhiteSpace(categoryRaw))
            {
                rowErrors.Add("Category is required.");
            }
            else if (!categoryByName.TryGetValue(categoryRaw, out categoryId))
            {
                rowErrors.Add("Category was not found.");
            }

            DateTime? dueDate = null;
            if (!TaskCsvParser.TryParseDueDate(dueDateRaw, out dueDate, out var dueDateError) && dueDateError is not null)
            {
                rowErrors.Add(dueDateError);
            }

            Guid assigneeId = default;
            if (string.IsNullOrWhiteSpace(assigneeEmail))
            {
                rowErrors.Add("Assignee email is required.");
            }
            else if (!isAdmin)
            {
                if (!string.Equals(assigneeEmail, callerEmail, StringComparison.OrdinalIgnoreCase))
                {
                    // Same message for unknown emails and other users — no account enumeration.
                    rowErrors.Add("You can only import tasks assigned to your own email.");
                }
                else
                {
                    assigneeId = creatorId;
                }
            }
            else if (accountByEmail is null ||
                     !accountByEmail.TryGetValue(assigneeEmail, out var account))
            {
                rowErrors.Add("Assignee email was not found.");
            }
            else
            {
                assigneeId = account.Id;
            }

            if (rowErrors.Count > 0)
            {
                errors[rowKey] = rowErrors.ToArray();
                continue;
            }

            pending.Add(new TaskItem
            {
                Id = Guid.NewGuid(),
                Title = title,
                Description = description,
                DueDate = dueDate,
                Status = status,
                Priority = priority,
                CategoryId = categoryId,
                AssigneeId = assigneeId,
                CreatorId = creatorId,
                CreatedAt = now,
                UpdatedAt = now,
                IsActive = true,
                DeletedAt = null
            });
        }

        if (errors.Count > 0)
        {
            logger.LogInformation(
                "Task CSV import failed for {UserId}: {ErrorCount} invalid row group(s), no tasks written",
                creatorId,
                errors.Count);
            throw new ValidationException(errors);
        }

        await taskRepository.AddRangeAsync(pending, cancellationToken);

        foreach (var task in pending)
        {
            await taskChangePublisher.PublishUpsertedAsync(
                new TaskSummary(
                    task.Id,
                    task.Title,
                    task.Description,
                    task.DueDate,
                    task.Status,
                    task.Priority,
                    task.CategoryId,
                    task.AssigneeId,
                    task.CreatorId,
                    task.CreatedAt,
                    task.UpdatedAt),
                cancellationToken);
        }

        logger.LogInformation(
            "Task CSV import succeeded for {UserId}: imported {ImportedCount} task(s)",
            creatorId,
            pending.Count);

        return new ImportTasksResult(pending.Count);
    }

    private static async Task<string> ReadUtf8LimitedAsync(
        Stream stream,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        await using var limited = new MemoryStream();
        var buffer = new byte[8192];
        var total = 0;

        while (true)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > maxBytes)
            {
                throw new InvalidDataException("CSV exceeds size limit.");
            }

            await limited.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        limited.Position = 0;
        using var reader = new StreamReader(
            limited,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
