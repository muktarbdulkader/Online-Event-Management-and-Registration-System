using EventSystem.Api.DTOs;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventSystem.Api.Controllers;

[ApiController]
[Route("api/activity-logs")]
[Produces("application/json")]
[Authorize(Roles = Roles.Administrator)]
public class ActivityLogsController : ControllerBase
{
    private readonly IActivityLogService _activityLogService;

    public ActivityLogsController(IActivityLogService activityLogService)
    {
        _activityLogService = activityLogService;
    }

    /// <summary>List system activity logs with optional search, date filter, and paging (Administrator only).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ActivityLogDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<PagedResult<ActivityLogDto>>>> GetLogs([FromQuery] ActivityLogFilterDto filter)
    {
        var result = await _activityLogService.GetLogsAsync(filter);
        return Ok(ApiResponse<PagedResult<ActivityLogDto>>.Ok(result, "Activity logs retrieved successfully."));
    }
}
