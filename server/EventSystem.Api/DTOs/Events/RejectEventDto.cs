using System.ComponentModel.DataAnnotations;

namespace EventSystem.Api.DTOs.Events;

public class RejectEventDto
{
    [Required(ErrorMessage = "Rejection reason is required.")]
    [StringLength(300, MinimumLength = 3, ErrorMessage = "Rejection reason must be between 3 and 300 characters.")]
    public string Reason { get; set; } = string.Empty;
}
