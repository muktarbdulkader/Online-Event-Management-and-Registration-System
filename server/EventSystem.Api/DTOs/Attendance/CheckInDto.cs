using System.ComponentModel.DataAnnotations;

namespace EventSystem.Api.DTOs.Attendance;

public class CheckInDto
{
    [Required(ErrorMessage = "Event ID is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Event ID must be a positive integer.")]
    public int EventId { get; set; }

    [Required(ErrorMessage = "Registration code is required.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Registration code must be between 3 and 30 characters.")]
    public string RegistrationCode { get; set; } = string.Empty;
}
