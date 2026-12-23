using EventSystem.Api.Helpers;

namespace EventSystem.Api.Models;

public class Registration
{
    public int RegistrationId { get; set; }
    public string RegistrationCode { get; set; } = string.Empty;
    public int EventId { get; set; }
    public int ParticipantId { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Confirmed;
    public DateTime RegisteredAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public Event Event { get; set; } = null!;
    public User Participant { get; set; } = null!;
    public Attendance? Attendance { get; set; }
}
