namespace EventSystem.Api.Models;

public class Attendance
{
    public int AttendanceId { get; set; }
    public int RegistrationId { get; set; }
    public DateTime CheckedInAt { get; set; }

    public Registration Registration { get; set; } = null!;
}
