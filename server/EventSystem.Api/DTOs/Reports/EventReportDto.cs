namespace EventSystem.Api.DTOs.Reports;

public class EventReportDto
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public int Capacity { get; set; }
    public int RegisteredCount { get; set; }
    public int AttendedCount { get; set; }
    public int CancelledCount { get; set; }
    public int SeatsLeft { get; set; }
    public double AttendanceRate { get; set; }
    public IReadOnlyList<EventReportParticipantDto> Participants { get; set; } = Array.Empty<EventReportParticipantDto>();
}

public class EventReportParticipantDto
{
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public int ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool IsCheckedIn { get; set; }
    public DateTime? CheckedInAt { get; set; }
}
