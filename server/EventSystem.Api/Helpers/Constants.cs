namespace EventSystem.Api.Helpers;

public enum RoleName
{
    Administrator,
    Organizer,
    Participant
}

public enum AccountStatus
{
    Active,
    Suspended
}

public enum EventStatus
{
    Pending,
    Approved,
    Rejected,
    Published,
    Cancelled
}

public enum RegistrationStatus
{
    Confirmed,
    Cancelled
}

public enum NotificationType
{
    RegistrationConfirmed,
    EventApproved,
    EventRejected,
    EventUpdated,
    EventCancelled
}

public static class Roles
{
    public const string Administrator = nameof(RoleName.Administrator);
    public const string Organizer = nameof(RoleName.Organizer);
    public const string Participant = nameof(RoleName.Participant);
}
