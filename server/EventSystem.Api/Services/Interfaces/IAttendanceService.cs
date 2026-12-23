using EventSystem.Api.DTOs.Attendance;

namespace EventSystem.Api.Services.Interfaces;

public interface IAttendanceService
{
    Task<AttendanceDto> CheckInAsync(int organizerId, CheckInDto dto);
    Task<IReadOnlyList<AttendanceDto>> GetEventAttendanceAsync(int eventId, int organizerId);
}
