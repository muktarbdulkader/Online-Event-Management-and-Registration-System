using EventSystem.Api.DTOs.Events;
using EventSystem.Api.Helpers;

namespace EventSystem.Api.Services.Interfaces;

public interface IEventService
{
    Task<PagedResult<EventDto>> GetPublishedEventsAsync(EventFilterDto filter);
    Task<EventDto> GetEventByIdAsync(int eventId, int currentUserId, string currentRole);
    Task<IReadOnlyList<EventDto>> GetMyEventsAsync(int organizerId);
    Task<EventDto> CreateEventAsync(int organizerId, EventCreateDto dto);
    Task<EventDto> UpdateEventAsync(int eventId, int organizerId, EventUpdateDto dto);
    Task<EventDto> PublishEventAsync(int eventId, int organizerId);
    Task<EventDto> CancelEventAsync(int eventId, int currentUserId, string currentRole);
    Task<PagedResult<EventDto>> GetAdminEventsAsync(AdminEventFilterDto filter);
    Task<IReadOnlyList<EventDto>> GetPendingEventsAsync();
    Task<EventDto> ApproveEventAsync(int eventId, int adminUserId);
    Task<EventDto> RejectEventAsync(int eventId, int adminUserId, RejectEventDto dto);
}
