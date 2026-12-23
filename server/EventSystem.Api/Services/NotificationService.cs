using EventSystem.Api.Data;
using EventSystem.Api.DTOs;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;

    public NotificationService(AppDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(int userId, NotificationType type, string message)
    {
        var safeMessage = message.Length > 300 ? message[..300] : message;
        _context.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = type,
            Message = safeMessage,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
    }

    public async Task CreateManyAsync(IEnumerable<int> userIds, NotificationType type, string message)
    {
        var distinctIds = userIds.Distinct().ToList();
        if (distinctIds.Count == 0)
        {
            return;
        }

        var safeMessage = message.Length > 300 ? message[..300] : message;
        var now = DateTime.UtcNow;

        foreach (var userId in distinctIds)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = type,
                Message = safeMessage,
                IsRead = false,
                CreatedAt = now
            });
        }

        await _context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<NotificationDto>> GetUserNotificationsAsync(int userId)
    {
        return await _context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto
            {
                NotificationId = n.NotificationId,
                Type = n.Type.ToString(),
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<int> GetUnreadCountAsync(int userId)
    {
        return await _context.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task MarkAsReadAsync(int userId, int notificationId)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId)
            ?? throw new NotFoundException($"Notification with ID {notificationId} was not found.");

        if (notification.UserId != userId)
        {
            throw new ForbiddenException("You can only mark your own notifications as read.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync();
        }
    }

    public async Task MarkAllAsReadAsync(int userId)
    {
        var unread = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        if (unread.Count == 0)
        {
            return;
        }

        foreach (var item in unread)
        {
            item.IsRead = true;
        }

        await _context.SaveChangesAsync();
    }
}
