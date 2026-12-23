using EventSystem.Api.DTOs.Reports;

namespace EventSystem.Api.Services.Interfaces;

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(int currentUserId, string currentRole);
    Task<SystemReportDto> GetSystemReportAsync(DateTime? from, DateTime? to);
    Task<EventReportDto> GetEventReportAsync(int eventId, int organizerId);
}
