using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;

namespace EventSystem.Api.Services.Interfaces;

public interface INotificationService
{
    Task CreateAsync(int userId, NotificationType type, string message);
    Task CreateManyAsync(IEnumerable<int> userIds, NotificationType type, string message);
    Task<IReadOnlyList<NotificationDto>> GetUserNotificationsAsync(int userId);
    Task<int> GetUnreadCountAsync(int userId);
    Task MarkAsReadAsync(int userId, int notificationId);
    Task MarkAllAsReadAsync(int userId);
}
