using EventSystem.Api.DTOs.Auth;
using EventSystem.Api.DTOs.Users;

namespace EventSystem.Api.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<UserDto> GetCurrentUserAsync(int userId);
}
