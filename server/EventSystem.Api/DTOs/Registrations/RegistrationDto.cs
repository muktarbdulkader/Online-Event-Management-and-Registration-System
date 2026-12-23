namespace EventSystem.Api.DTOs.Registrations;

public class RegistrationDto
{
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string EventLocation { get; set; } = string.Empty;
    public DateTime EventStartDateTime { get; set; }
    public DateTime? EventEndDateTime { get; set; }
    public string EventStatus { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int ParticipantId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool IsCheckedIn { get; set; }
    public DateTime? CheckedInAt { get; set; }
}
