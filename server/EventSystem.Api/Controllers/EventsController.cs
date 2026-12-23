using EventSystem.Api.DTOs.Events;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>Browse, search, and filter published events.</summary>
    [HttpGet("events")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EventDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<EventDto>>>> GetPublishedEvents([FromQuery] EventFilterDto filter)
    {
        var result = await _eventService.GetPublishedEventsAsync(filter);
        var message = result.TotalCount == 0 ? "No events found matching your criteria." : "Events retrieved successfully.";
        return Ok(ApiResponse<PagedResult<EventDto>>.Ok(result, message));
    }

    /// <summary>Get event details. Participants can only view Published events; owner and admin can view any status.</summary>
    [HttpGet("events/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EventDto>>> GetById(int id)
    {
        var ev = await _eventService.GetEventByIdAsync(id, User.GetUserId(), User.GetUserRole());
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event retrieved successfully."));
    }

    /// <summary>List events created by the currently logged-in organizer.</summary>
    [HttpGet("events/mine")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EventDto>>>> GetMyEvents()
    {
        var events = await _eventService.GetMyEventsAsync(User.GetUserId());
        return Ok(ApiResponse<IReadOnlyList<EventDto>>.Ok(events, "Organizer events retrieved successfully."));
    }

    /// <summary>Create a new event and submit it for administrator approval (Status: Pending).</summary>
    [HttpPost("events")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<EventDto>>> CreateEvent([FromBody] EventCreateDto dto)
    {
        var ev = await _eventService.CreateEventAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = ev.EventId }, ApiResponse<EventDto>.Ok(ev, "Event submitted for administrator approval."));
    }

    /// <summary>Update an owned event. Rejected events resubmit as Pending; published events notify confirmed participants.</summary>
    [HttpPut("events/{id:int}")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EventDto>>> UpdateEvent(int id, [FromBody] EventUpdateDto dto)
    {
        var ev = await _eventService.UpdateEventAsync(id, User.GetUserId(), dto);
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event updated successfully."));
    }

    /// <summary>Publish an Approved event owned by the organizer.</summary>
    [HttpPost("events/{id:int}/publish")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EventDto>>> PublishEvent(int id)
    {
        var ev = await _eventService.PublishEventAsync(id, User.GetUserId());
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event published successfully."));
    }

    /// <summary>Cancel a Pending, Approved, or Published event (owner organizer or Administrator).</summary>
    [HttpPost("events/{id:int}/cancel")]
    [Authorize(Roles = $"{Roles.Organizer},{Roles.Administrator}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EventDto>>> CancelEvent(int id)
    {
        var ev = await _eventService.CancelEventAsync(id, User.GetUserId(), User.GetUserRole());
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event cancelled successfully."));
    }

    /// <summary>List all events across statuses for administration (Administrator only).</summary>
    [HttpGet("admin/events")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EventDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<EventDto>>>> GetAdminEvents([FromQuery] AdminEventFilterDto filter)
    {
        var result = await _eventService.GetAdminEventsAsync(filter);
        return Ok(ApiResponse<PagedResult<EventDto>>.Ok(result, "Events retrieved successfully."));
    }

    /// <summary>List all Pending events awaiting administrator review.</summary>
    [HttpGet("admin/events/pending")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<EventDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EventDto>>>> GetPendingEvents()
    {
        var events = await _eventService.GetPendingEventsAsync();
        return Ok(ApiResponse<IReadOnlyList<EventDto>>.Ok(events, "Pending events retrieved successfully."));
    }

    /// <summary>Approve a Pending event (Administrator only).</summary>
    [HttpPost("admin/events/{id:int}/approve")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EventDto>>> ApproveEvent(int id)
    {
        var ev = await _eventService.ApproveEventAsync(id, User.GetUserId());
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event approved successfully."));
    }

    /// <summary>Reject a Pending event with a required reason (Administrator only).</summary>
    [HttpPost("admin/events/{id:int}/reject")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EventDto>>> RejectEvent(int id, [FromBody] RejectEventDto dto)
    {
        var ev = await _eventService.RejectEventAsync(id, User.GetUserId(), dto);
        return Ok(ApiResponse<EventDto>.Ok(ev, "Event rejected successfully."));
    }
}
