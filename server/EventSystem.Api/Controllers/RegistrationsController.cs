using EventSystem.Api.DTOs.Registrations;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public RegistrationsController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    /// <summary>Register the current participant for a published event.</summary>
    [HttpPost("events/{id:int}/registrations")]
    [Authorize(Roles = Roles.Participant)]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationDto>>> Register(int id)
    {
        var registration = await _registrationService.RegisterAsync(id, User.GetUserId());
        return StatusCode(StatusCodes.Status201Created, ApiResponse<RegistrationDto>.Ok(registration, "Registration confirmed successfully."));
    }

    /// <summary>List all registrations belonging to the current participant.</summary>
    [HttpGet("registrations/mine")]
    [Authorize(Roles = Roles.Participant)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegistrationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RegistrationDto>>>> GetMine()
    {
        var registrations = await _registrationService.GetMyRegistrationsAsync(User.GetUserId());
        return Ok(ApiResponse<IReadOnlyList<RegistrationDto>>.Ok(registrations, "Registrations retrieved successfully."));
    }

    /// <summary>Get the digital ticket and base64 PNG QR code for a participant's registration.</summary>
    [HttpGet("registrations/{id:int}/ticket")]
    [Authorize(Roles = Roles.Participant)]
    [ProducesResponseType(typeof(ApiResponse<TicketDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<TicketDto>>> GetTicket(int id)
    {
        var ticket = await _registrationService.GetTicketAsync(id, User.GetUserId());
        return Ok(ApiResponse<TicketDto>.Ok(ticket, "Ticket retrieved successfully."));
    }

    /// <summary>Cancel a confirmed registration before the event starts.</summary>
    [HttpPost("registrations/{id:int}/cancel")]
    [Authorize(Roles = Roles.Participant)]
    [ProducesResponseType(typeof(ApiResponse<RegistrationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RegistrationDto>>> Cancel(int id)
    {
        var registration = await _registrationService.CancelRegistrationAsync(id, User.GetUserId());
        return Ok(ApiResponse<RegistrationDto>.Ok(registration, "Registration cancelled successfully."));
    }

    /// <summary>List registrations for an event owned by the organizer.</summary>
    [HttpGet("events/{id:int}/registrations")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegistrationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RegistrationDto>>>> GetEventRegistrations(int id, [FromQuery] string? search)
    {
        var registrations = await _registrationService.GetEventRegistrationsAsync(id, User.GetUserId(), search);
        return Ok(ApiResponse<IReadOnlyList<RegistrationDto>>.Ok(registrations, "Event registrations retrieved successfully."));
    }
}
