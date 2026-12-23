using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Users;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLogService;

    public UserService(AppDbContext context, IActivityLogService activityLogService)
    {
        _context = context;
        _activityLogService = activityLogService;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(UserFilterDto filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role) &&
            Enum.TryParse<RoleName>(filter.Role.Trim(), ignoreCase: true, out var roleEnum))
        {
            query = query.Where(u => u.Role.RoleName == roleEnum);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            Enum.TryParse<AccountStatus>(filter.Status.Trim(), ignoreCase: true, out var statusEnum))
        {
            query = query.Where(u => u.AccountStatus == statusEnum);
        }

        var totalCount = await query.CountAsync();
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role.RoleName.ToString(),
                AccountStatus = u.AccountStatus.ToString(),
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<UserDto>
        {
            Items = users,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserDto> UpdateProfileAsync(int userId, UpdateProfileDto dto)
    {
        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new NotFoundException("User account was not found.");

        user.FullName = dto.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        await _context.SaveChangesAsync();

        return AuthService.MapToUserDto(user);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new NotFoundException("User account was not found.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
        {
            throw new ValidationException("currentPassword", "Current password is incorrect.");
        }

        if (dto.NewPassword == dto.CurrentPassword)
        {
            throw new ValidationException("newPassword", "New password must be different from the current password.");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(userId, "Password changed", $"User {user.Email} changed their password.");
    }

    public async Task<UserDto> UpdateStatusAsync(int adminUserId, int targetUserId, UpdateUserStatusDto dto)
    {
        if (!Enum.TryParse<AccountStatus>(dto.AccountStatus.Trim(), ignoreCase: true, out var newStatus))
        {
            throw new ValidationException("accountStatus", "Account status must be 'Active' or 'Suspended'.");
        }

        if (adminUserId == targetUserId && newStatus == AccountStatus.Suspended)
        {
            throw new BusinessRuleException("Administrators cannot suspend their own account.");
        }

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == targetUserId)
            ?? throw new NotFoundException($"User with ID {targetUserId} was not found.");

        var oldStatus = user.AccountStatus;
        user.AccountStatus = newStatus;
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(
            adminUserId,
            "User status changed",
            $"User {user.Email} (ID {user.UserId}) changed from {oldStatus} to {newStatus}.");

        return AuthService.MapToUserDto(user);
    }

    public async Task<UserDto> UpdateRoleAsync(int adminUserId, int targetUserId, UpdateUserRoleDto dto)
    {
        if (!Enum.TryParse<RoleName>(dto.Role.Trim(), ignoreCase: true, out var newRoleEnum))
        {
            throw new ValidationException("role", "Role must be 'Administrator', 'Organizer', or 'Participant'.");
        }

        if (adminUserId == targetUserId)
        {
            throw new BusinessRuleException("Administrators cannot change their own role.");
        }

        var user = await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == targetUserId)
            ?? throw new NotFoundException($"User with ID {targetUserId} was not found.");

        var newRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == newRoleEnum)
            ?? throw new NotFoundException($"Role '{newRoleEnum}' was not found.");

        var oldRoleName = user.Role.RoleName;
        user.RoleId = newRole.RoleId;
        user.Role = newRole;
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(
            adminUserId,
            "User role changed",
            $"User {user.Email} (ID {user.UserId}) role changed from {oldRoleName} to {newRoleEnum}.");

        return AuthService.MapToUserDto(user);
    }
}
