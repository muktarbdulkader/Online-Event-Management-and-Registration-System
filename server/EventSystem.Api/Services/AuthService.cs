using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Auth;
using EventSystem.Api.DTOs.Users;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly ITokenService _tokenService;
    private readonly IActivityLogService _activityLogService;

    public AuthService(
        AppDbContext context,
        ITokenService tokenService,
        IActivityLogService activityLogService)
    {
        _context = context;
        _tokenService = tokenService;
        _activityLogService = activityLogService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var requestedRole = dto.Role.Trim();

        if (!Enum.TryParse<RoleName>(requestedRole, ignoreCase: true, out var roleEnum) ||
            roleEnum == RoleName.Administrator)
        {
            throw new ValidationException("role", "Public registration is only allowed for Participant or Organizer.");
        }

        var emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == email);
        if (emailExists)
        {
            throw new ConflictException("An account with this email address already exists.",
                new Dictionary<string, string[]> { ["email"] = new[] { "This email address is already registered." } });
        }

        var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == roleEnum)
            ?? throw new NotFoundException($"Role '{roleEnum}' was not found in the database.");

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
            RoleId = role.RoleId,
            AccountStatus = AccountStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        user.Role = role;
        await _activityLogService.LogAsync(user.UserId, "User registered", $"Email: {user.Email}, Role: {role.RoleName}");

        var token = _tokenService.GenerateToken(user);
        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = _tokenService.GetExpirationUtc(),
            User = MapToUserDto(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            await _activityLogService.LogAsync(user?.UserId, "Login failed", $"Invalid credentials for email: {email}");
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (user.AccountStatus == AccountStatus.Suspended)
        {
            await _activityLogService.LogAsync(user.UserId, "Login failed", $"Suspended account attempted login: {email}");
            throw new ForbiddenException("Your account is suspended.");
        }

        await _activityLogService.LogAsync(user.UserId, "Login succeeded", $"Email: {user.Email}");

        var token = _tokenService.GenerateToken(user);
        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = _tokenService.GetExpirationUtc(),
            User = MapToUserDto(user)
        };
    }

    public async Task<UserDto> GetCurrentUserAsync(int userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new NotFoundException("User account was not found.");

        return MapToUserDto(user);
    }

    internal static UserDto MapToUserDto(User user) => new()
    {
        UserId = user.UserId,
        FullName = user.FullName,
        Email = user.Email,
        Phone = user.Phone,
        Role = user.Role.RoleName.ToString(),
        AccountStatus = user.AccountStatus.ToString(),
        CreatedAt = user.CreatedAt
    };
}
