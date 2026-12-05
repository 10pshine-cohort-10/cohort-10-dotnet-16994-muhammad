using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Categories;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(ICategoryReadService categoryReadService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryReadModel>>> GetAll(
        CancellationToken cancellationToken)
    {
        var categories = await categoryReadService.GetAllAsync(cancellationToken);
        return Ok(categories);
    }
}
