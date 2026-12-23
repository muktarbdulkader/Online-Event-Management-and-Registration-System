using EventSystem.Api.Helpers;

namespace EventSystem.Api.Models;

public class Event
{
    public int EventId { get; set; }
    public int OrganizerId { get; set; }
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
    public int Capacity { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Pending;
    public string? RejectionReason { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User Organizer { get; set; } = null!;
    public User? Reviewer { get; set; }
    public Category Category { get; set; } = null!;
    public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
}
