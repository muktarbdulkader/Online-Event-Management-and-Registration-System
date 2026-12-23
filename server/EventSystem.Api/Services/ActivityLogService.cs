using EventSystem.Api.Data;
using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class ActivityLogService : IActivityLogService
{
    private readonly AppDbContext _context;

    public ActivityLogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(int? userId, string action, string? details = null)
    {
        var safeAction = action.Length > 100 ? action[..100] : action;
        var safeDetails = details is { Length: > 300 } ? details[..300] : details;

        _context.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = safeAction,
            Details = safeDetails,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
    }

    public async Task<PagedResult<ActivityLogDto>> GetLogsAsync(ActivityLogFilterDto filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _context.ActivityLogs
            .AsNoTracking()
            .Include(l => l.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(l =>
                l.Action.Contains(term) ||
                (l.Details != null && l.Details.Contains(term)) ||
                (l.User != null && (l.User.FullName.Contains(term) || l.User.Email.Contains(term))));
        }

        if (filter.From.HasValue)
        {
            query = query.Where(l => l.CreatedAt >= filter.From.Value);
        }

        if (filter.To.HasValue)
        {
            query = query.Where(l => l.CreatedAt <= filter.To.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new ActivityLogDto
            {
                LogId = l.LogId,
                UserId = l.UserId,
                UserName = l.User != null ? l.User.FullName : null,
                UserEmail = l.User != null ? l.User.Email : null,
                Action = l.Action,
                Details = l.Details,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<ActivityLogDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
