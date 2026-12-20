using Microsoft.AspNetCore.Mvc;
using Wane.Application.Users;
using Wane.Application.Users.Dtos;

namespace Wane.Api.Controllers;

/// <summary>Endpoints to manage the login of the platform.</summary>
[ApiController]
[Route("user")]
public class UserController : ControllerBase
{
    private readonly UserService _userService;

    /// <summary>Creates the controller.</summary>
    /// <param name="userService">The service that changes the login.</param>
    public UserController(UserService userService)
    {
        _userService = userService;
    }

    /// <summary>EditUser</summary>
    /// <remarks>Changes the username, the password or both. A field that is <c>null</c> is kept.</remarks>
    /// <param name="editUserRequest">The new username and the new password.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The id of the user and when it was last changed.</returns>
    [HttpPatch("")]
    public async Task<ActionResult<UserUpdatedResponse>> EditUser(
        [FromBody] EditUserRequest editUserRequest,
        CancellationToken cancellationToken
    )
    {
        return await _userService.EditUser(editUserRequest, cancellationToken);
    }
}
