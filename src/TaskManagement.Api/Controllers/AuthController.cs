using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Auth;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IRegisterUserService registerUserService,
    ILoginUserService loginUserService,
    IProfileService profileService) : ControllerBase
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

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginUserResult), StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginUserResult>> Login(
        [FromBody] LoginUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await loginUserService.LoginAsync(request, cancellationToken);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfile), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfile>> Me(CancellationToken cancellationToken)
    {
        var profile = await profileService.GetCurrentProfileAsync(cancellationToken);
        return Ok(profile);
    }

    [Authorize]
    [HttpGet("verify")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Verify() => NoContent();
}
