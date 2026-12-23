using EventSystem.Api.DTOs.Attendance;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize(Roles = Roles.Organizer)]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    /// <summary>Verify a scanned QR registration code and record attendance.</summary>
    [HttpPost("attendance/check-in")]
    [ProducesResponseType(typeof(ApiResponse<AttendanceDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<AttendanceDto>>> CheckIn([FromBody] CheckInDto dto)
    {
        var attendance = await _attendanceService.CheckInAsync(User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AttendanceDto>.Ok(attendance, "Attendee checked in successfully."));
    }

    /// <summary>List all checked-in attendees for an event owned by the organizer.</summary>
    [HttpGet("events/{id:int}/attendance")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttendanceDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttendanceDto>>>> GetEventAttendance(int id)
    {
        var attendance = await _attendanceService.GetEventAttendanceAsync(id, User.GetUserId());
        return Ok(ApiResponse<IReadOnlyList<AttendanceDto>>.Ok(attendance, "Event attendance retrieved successfully."));
    }
}
