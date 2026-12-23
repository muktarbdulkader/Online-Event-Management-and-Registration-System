using EventSystem.Api.DTOs.Reports;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>Get role-specific dashboard summary metrics.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DashboardDto>>> GetDashboard()
    {
        var dashboard = await _reportService.GetDashboardAsync(User.GetUserId(), User.GetUserRole());
        return Ok(ApiResponse<DashboardDto>.Ok(dashboard, "Dashboard metrics retrieved successfully."));
    }

    /// <summary>Get system-wide reports filtered by an optional date range (Administrator only).</summary>
    [HttpGet("system")]
    [Authorize(Roles = Roles.Administrator)]
    [ProducesResponseType(typeof(ApiResponse<SystemReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<SystemReportDto>>> GetSystemReport([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var report = await _reportService.GetSystemReportAsync(from, to);
        var message = report.TotalEvents == 0 && report.TotalRegistrations == 0 && report.TotalAttendance == 0
            ? "No records found for the selected reporting period."
            : "System report retrieved successfully.";
        return Ok(ApiResponse<SystemReportDto>.Ok(report, message));
    }

    /// <summary>Get registration and attendance report for an event owned by the organizer.</summary>
    [HttpGet("events/{id:int}")]
    [Authorize(Roles = Roles.Organizer)]
    [ProducesResponseType(typeof(ApiResponse<EventReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EventReportDto>>> GetEventReport(int id)
    {
        var report = await _reportService.GetEventReportAsync(id, User.GetUserId());
        var message = report.RegisteredCount == 0 && report.CancelledCount == 0
            ? "No registration data is available for this event yet."
            : "Event report retrieved successfully.";
        return Ok(ApiResponse<EventReportDto>.Ok(report, message));
    }
}
