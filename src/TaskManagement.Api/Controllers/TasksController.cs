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
    ICountTasksService countTasksService) : ControllerBase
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
