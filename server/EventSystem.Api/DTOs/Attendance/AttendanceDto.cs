namespace EventSystem.Api.DTOs.Attendance;

public class AttendanceDto
{
    public int AttendanceId { get; set; }
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public int ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public DateTime CheckedInAt { get; set; }
}
