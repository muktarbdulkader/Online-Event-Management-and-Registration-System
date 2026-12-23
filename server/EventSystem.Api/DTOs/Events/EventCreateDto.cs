using System.ComponentModel.DataAnnotations;

namespace EventSystem.Api.DTOs.Events;

public class EventCreateDto
{
    [Required(ErrorMessage = "Category is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Event title is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Event description is required.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 2000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Event location is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Location must be between 2 and 200 characters.")]
    public string Location { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date and time is required.")]
    public DateTime StartDateTime { get; set; }

    public DateTime? EndDateTime { get; set; }

    [Required(ErrorMessage = "Capacity is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be a positive integer.")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "Registration deadline is required.")]
    public DateTime RegistrationDeadline { get; set; }
}
