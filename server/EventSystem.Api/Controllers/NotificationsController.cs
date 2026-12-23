using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Produces("application/json")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    /// <summary>List the current user's notifications.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationDto>>>> GetNotifications()
    {
        var items = await _notificationService.GetUserNotificationsAsync(User.GetUserId());
        return Ok(ApiResponse<IReadOnlyList<NotificationDto>>.Ok(items, "Notifications retrieved successfully."));
    }

    /// <summary>Get the count of unread notifications for the current user.</summary>
    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> GetUnreadCount()
    {
        var count = await _notificationService.GetUnreadCountAsync(User.GetUserId());
        return Ok(ApiResponse<object>.Ok(new { unreadCount = count }, "Unread count retrieved successfully."));
    }

    /// <summary>Mark a specific notification as read.</summary>
    [HttpPut("{id:int}/read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> MarkAsRead(int id)
    {
        await _notificationService.MarkAsReadAsync(User.GetUserId(), id);
        return Ok(ApiResponse.OkMessage("Notification marked as read."));
    }

    /// <summary>Mark all notifications for the current user as read.</summary>
    [HttpPut("read-all")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse>> MarkAllAsRead()
    {
        await _notificationService.MarkAllAsReadAsync(User.GetUserId());
        return Ok(ApiResponse.OkMessage("All notifications marked as read."));
    }
}
