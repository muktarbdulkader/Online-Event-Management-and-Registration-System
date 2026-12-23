using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;

namespace EventSystem.Api.Services.Interfaces;

public interface IActivityLogService
{
    Task LogAsync(int? userId, string action, string? details = null);
    Task<PagedResult<ActivityLogDto>> GetLogsAsync(ActivityLogFilterDto filter);
}
