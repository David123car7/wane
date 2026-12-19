using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wane.Application.Auth;
using Wane.Application.Auth.Dtos;

namespace Wane.Api.Controllers;

/// <summary>The routes to log in, refresh a session and log out, plus a health check.</summary>
[ApiController]
[Route("auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    /// <summary>Creates the controller.</summary>
    /// <param name="authService">The login use cases.</param>
    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Health</summary>
    /// <remarks>Tells the caller that the API is running. It needs no login.</remarks>
    /// <returns>A 200 response with the status <c>healthy</c>.</returns>
    [AllowAnonymous]
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy" });
    }

    /// <summary>Login</summary>
    /// <remarks>Checks the credentials and starts a session.</remarks>
    /// <param name="loginRequest">The username and the password.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>An access token and a refresh token.</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest loginRequest,
        CancellationToken cancellationToken
    )
    {
        var response = await _authService.Login(loginRequest, cancellationToken);
        return Ok(response);
    }

    /// <summary>Logout</summary>
    /// <remarks>Ends the session of a device by revoking its refresh token.</remarks>
    /// <param name="refreshTokenRequest">The refresh token to revoke.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>An empty 200 response. Logging out twice is not an error.</returns>
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest refreshTokenRequest,
        CancellationToken cancellationToken
    )
    {
        await _authService.Logout(refreshTokenRequest.RefreshToken, cancellationToken);
        return Ok();
    }

    /// <summary>Refresh</summary>
    /// <remarks>
    /// Exchanges a refresh token for a new access token and a new refresh token. The presented
    /// refresh token stops working.
    /// </remarks>
    /// <param name="refreshTokenRequest">The refresh token the client holds.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>A new access token and a new refresh token.</returns>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest refreshTokenRequest,
        CancellationToken cancellationToken
    )
    {
        var response = await _authService.RefreshSession(
            refreshTokenRequest.RefreshToken,
            cancellationToken
        );
        return Ok(response);
    }
}
