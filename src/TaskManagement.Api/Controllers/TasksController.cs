using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/tasks")]
public sealed class TasksController(
    ICreateTaskService createTaskService,
    IListTasksService listTasksService,
    IGetTaskService getTaskService,
    IUpdateTaskService updateTaskService,
    IDeleteTaskService deleteTaskService,
    ICountTasksService countTasksService,
    IExportTasksService exportTasksService,
    IImportTasksService importTasksService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(TaskListResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskListResult>> List(
        [FromQuery] ListTasksQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await listTasksService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("counts")]
    [ProducesResponseType(typeof(TaskStatusCounts), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskStatusCounts>> Counts(
        CancellationToken cancellationToken)
    {
        var result = await countTasksService.CountAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("export")]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(
        [FromQuery] ExportTasksQuery query,
        CancellationToken cancellationToken = default)
    {
        var result = await exportTasksService.ExportAsync(query, cancellationToken);
        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskSummary>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await getTaskService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateTaskResult), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateTaskResult>> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await createTaskService.CreateAsync(request, cancellationToken);
        return Created($"/api/tasks/{result.Id}", result);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TaskCsvLimits.MaxImportBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = TaskCsvLimits.MaxImportBytes + 64 * 1024)]
    [ProducesResponseType(typeof(ImportTasksResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportTasksResult>> Import(
        IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["File"] = ["CSV file is required."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request"
            });
        }

        if (file.Length > TaskCsvLimits.MaxImportBytes)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["File"] = [$"CSV file must be {TaskCsvLimits.MaxImportBytes / (1024 * 1024)} MB or smaller."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request"
            });
        }

        await using var stream = file.OpenReadStream();
        var result = await importTasksService.ImportAsync(stream, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskSummary>> Update(
        Guid id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var result = await updateTaskService.UpdateAsync(id, request, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await deleteTaskService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
