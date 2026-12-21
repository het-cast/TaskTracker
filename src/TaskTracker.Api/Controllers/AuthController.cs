using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Auth;

namespace TaskTracker.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // [AllowAnonymous] opts OUT of the global "must be authenticated" fallback policy.
    // Only endpoints you can call without a token get it.
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken
    )
    {
        UserResponse user = await _authService.RegisterAsync(request, cancellationToken);

        // Registering does NOT log you in: the client calls /login next. Keeps one path that
        // issues tokens, and leaves room for "confirm your email first" later.
        return CreatedAtAction(nameof(Me), null, user);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken
    )
    {
        AuthResponse tokens = await _authService.LoginAsync(request, cancellationToken);
        return Ok(tokens);
    }

    // Anonymous on purpose: it's called exactly WHEN the access token has expired.
    // The refresh token in the body is the credential.
    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken
    )
    {
        AuthResponse tokens = await _authService.RefreshAsync(request, cancellationToken);
        return Ok(tokens);
    }

    // Anonymous too: you must be able to log out even with an expired access token.
    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(
        RefreshTokenRequest request,
        CancellationToken cancellationToken
    )
    {
        await _authService.LogoutAsync(request, cancellationToken);
        return NoContent();
    }

    // No attribute needed: the fallback policy already requires an authenticated user.
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        UserResponse user = await _authService.GetCurrentUserAsync(cancellationToken);
        return Ok(user);
    }
}
