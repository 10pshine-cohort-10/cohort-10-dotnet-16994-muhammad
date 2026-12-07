using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/tasks")]
public sealed class TasksController(
    ICreateTaskService createTaskService,
    IListTasksService listTasksService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(TaskListResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskListResult>> List(
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var result = await listTasksService.ListAsync(page, cancellationToken);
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
}
