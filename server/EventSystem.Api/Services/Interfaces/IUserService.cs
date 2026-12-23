using EventSystem.Api.DTOs.Users;
using EventSystem.Api.Helpers;

namespace EventSystem.Api.Services.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetUsersAsync(UserFilterDto filter);
    Task<UserDto> UpdateProfileAsync(int userId, UpdateProfileDto dto);
    Task ChangePasswordAsync(int userId, ChangePasswordDto dto);
    Task<UserDto> UpdateStatusAsync(int adminUserId, int targetUserId, UpdateUserStatusDto dto);
    Task<UserDto> UpdateRoleAsync(int adminUserId, int targetUserId, UpdateUserRoleDto dto);
}
