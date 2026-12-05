using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Auth;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IRegisterUserService registerUserService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterUserResult), StatusCodes.Status201Created)]
    public async Task<ActionResult<RegisterUserResult>> Register(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await registerUserService.RegisterAsync(request, cancellationToken);
        return Created($"/api/auth/register/{result.Id}", result);
    }
}
