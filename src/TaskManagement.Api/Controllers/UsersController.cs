using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Auth;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(IAccountListService accountListService) : ControllerBase
{
    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AccountSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AccountSummary>>> List(
        CancellationToken cancellationToken)
    {
        var accounts = await accountListService.ListAsync(cancellationToken);
        return Ok(accounts);
    }
}
