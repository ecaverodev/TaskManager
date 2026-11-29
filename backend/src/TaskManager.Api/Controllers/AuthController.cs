using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Filters;
using TaskManager.Application.Auth.Commands.Login;
using TaskManager.Application.Auth.Commands.RegisterUser;
using TaskManager.Application.Auth.Queries.GetCurrentUser;
using TaskManager.Application.Dtos;

namespace TaskManager.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("register")]
    [AllowAnonymous]
    [SuccessMessage(SuccessMessages.AccountCreated)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var registerUser = new RegisterUserCommand(request.Email, request.FullName, request.Password);
        var authResponse = await Sender.Send(registerUser, cancellationToken);
        return CreatedAtAction(nameof(GetCurrentUser), null, authResponse);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken));

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> GetCurrentUser(CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetCurrentUserQuery(CurrentUserId), cancellationToken));
}
