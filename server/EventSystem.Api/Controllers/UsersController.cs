using EventSystem.Api.DTOs.Users;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>Update the current user's name and phone number.</summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var user = await _userService.UpdateProfileAsync(User.GetUserId(), dto);
        return Ok(ApiResponse<UserDto>.Ok(user, "Profile updated successfully."));
    }

    /// <summary>Change the current user's password.</summary>
    [HttpPut("me/password")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResponse>> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _userService.ChangePasswordAsync(User.GetUserId(), dto);
        return Ok(ApiResponse.OkMessage("Password updated successfully."));
    }

    /// <summary>List all users with optional filtering and pagination (Administrator only).</summary>
    [HttpGet]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> GetUsers([FromQuery] UserFilterDto filter)
    {
        var result = await _userService.GetUsersAsync(filter);
        return Ok(ApiResponse<PagedResult<UserDto>>.Ok(result, "Users retrieved successfully."));
    }

    /// <summary>Activate or suspend a user account (Administrator only).</summary>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateStatus(int id, [FromBody] UpdateUserStatusDto dto)
    {
        var user = await _userService.UpdateStatusAsync(User.GetUserId(), id, dto);
        return Ok(ApiResponse<UserDto>.Ok(user, "User account status updated successfully."));
    }

    /// <summary>Change a user's role (Administrator only).</summary>
    [HttpPut("{id:int}/role")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateRole(int id, [FromBody] UpdateUserRoleDto dto)
    {
        var user = await _userService.UpdateRoleAsync(User.GetUserId(), id, dto);
        return Ok(ApiResponse<UserDto>.Ok(user, "User role updated successfully."));
    }
}
