using System.Globalization;
using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Reports;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardDto> GetDashboardAsync(int currentUserId, string currentRole)
    {
        var metrics = new Dictionary<string, int>();

        if (string.Equals(currentRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase))
        {
            metrics["totalUsers"] = await _context.Users.CountAsync();
            metrics["totalEvents"] = await _context.Events.CountAsync();
            metrics["pendingEvents"] = await _context.Events.CountAsync(e => e.Status == EventStatus.Pending);
            metrics["publishedEvents"] = await _context.Events.CountAsync(e => e.Status == EventStatus.Published);
            metrics["totalRegistrations"] = await _context.Registrations.CountAsync(r => r.Status == RegistrationStatus.Confirmed);
            metrics["totalAttendance"] = await _context.Attendance.CountAsync();
            metrics["unreadNotifications"] = await _context.Notifications.CountAsync(n => n.UserId == currentUserId && !n.IsRead);
        }
        else if (string.Equals(currentRole, Roles.Organizer, StringComparison.OrdinalIgnoreCase))
        {
            metrics["myEvents"] = await _context.Events.CountAsync(e => e.OrganizerId == currentUserId);
            metrics["pendingEvents"] = await _context.Events.CountAsync(e => e.OrganizerId == currentUserId && e.Status == EventStatus.Pending);
            metrics["approvedEvents"] = await _context.Events.CountAsync(e => e.OrganizerId == currentUserId && e.Status == EventStatus.Approved);
            metrics["publishedEvents"] = await _context.Events.CountAsync(e => e.OrganizerId == currentUserId && e.Status == EventStatus.Published);
            metrics["totalRegistrations"] = await _context.Registrations.CountAsync(r => r.Event.OrganizerId == currentUserId && r.Status == RegistrationStatus.Confirmed);
            metrics["totalAttendance"] = await _context.Attendance.CountAsync(a => a.Registration.Event.OrganizerId == currentUserId);
            metrics["unreadNotifications"] = await _context.Notifications.CountAsync(n => n.UserId == currentUserId && !n.IsRead);
        }
        else
        {
            var now = DateTime.UtcNow;
            metrics["availableEvents"] = await _context.Events.CountAsync(e => e.Status == EventStatus.Published && e.RegistrationDeadline > now);
            metrics["myRegistrations"] = await _context.Registrations.CountAsync(r => r.ParticipantId == currentUserId && r.Status == RegistrationStatus.Confirmed);
            metrics["upcomingEvents"] = await _context.Registrations.CountAsync(r =>
                r.ParticipantId == currentUserId &&
                r.Status == RegistrationStatus.Confirmed &&
                r.Event.StartDateTime > now);
            metrics["attendedEvents"] = await _context.Attendance.CountAsync(a => a.Registration.ParticipantId == currentUserId);
            metrics["unreadNotifications"] = await _context.Notifications.CountAsync(n => n.UserId == currentUserId && !n.IsRead);
        }

        return new DashboardDto
        {
            Role = currentRole,
            Metrics = metrics
        };
    }

    public async Task<SystemReportDto> GetSystemReportAsync(DateTime? from, DateTime? to)
    {
        var usersQuery = _context.Users.AsNoTracking().AsQueryable();
        var eventsQuery = _context.Events.AsNoTracking().AsQueryable();
        var regsQuery = _context.Registrations.AsNoTracking().AsQueryable();
        var attendanceQuery = _context.Attendance.AsNoTracking().AsQueryable();

        if (from.HasValue)
        {
            var fromUtc = from.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(from.Value, DateTimeKind.Utc)
                : from.Value.ToUniversalTime();
            usersQuery = usersQuery.Where(u => u.CreatedAt >= fromUtc);
            eventsQuery = eventsQuery.Where(e => e.CreatedAt >= fromUtc);
            regsQuery = regsQuery.Where(r => r.RegisteredAt >= fromUtc);
            attendanceQuery = attendanceQuery.Where(a => a.CheckedInAt >= fromUtc);
        }

        if (to.HasValue)
        {
            var toUtc = to.Value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(to.Value, DateTimeKind.Utc)
                : to.Value.ToUniversalTime();
            usersQuery = usersQuery.Where(u => u.CreatedAt <= toUtc);
            eventsQuery = eventsQuery.Where(e => e.CreatedAt <= toUtc);
            regsQuery = regsQuery.Where(r => r.RegisteredAt <= toUtc);
            attendanceQuery = attendanceQuery.Where(a => a.CheckedInAt <= toUtc);
        }

        var registrationsByMonthRaw = await regsQuery
            .GroupBy(r => new { r.RegisteredAt.Year, r.RegisteredAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync();

        var registrationsPerMonth = registrationsByMonthRaw
            .Select(x => new MonthlyRegistrationDto
            {
                Year = x.Year,
                Month = x.Month,
                Label = $"{CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(x.Month)} {x.Year}",
                Count = x.Count
            })
            .ToList();

        var eventsPerCategory = await eventsQuery
            .GroupBy(e => new { e.CategoryId, e.Category.CategoryName })
            .Select(g => new CategoryEventCountDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.CategoryName,
                EventCount = g.Count()
            })
            .OrderByDescending(x => x.EventCount)
            .ThenBy(x => x.CategoryName)
            .ToListAsync();

        return new SystemReportDto
        {
            From = from,
            To = to,
            TotalUsers = await usersQuery.CountAsync(),
            TotalEvents = await eventsQuery.CountAsync(),
            PendingEvents = await eventsQuery.CountAsync(e => e.Status == EventStatus.Pending),
            ApprovedEvents = await eventsQuery.CountAsync(e => e.Status == EventStatus.Approved),
            RejectedEvents = await eventsQuery.CountAsync(e => e.Status == EventStatus.Rejected),
            PublishedEvents = await eventsQuery.CountAsync(e => e.Status == EventStatus.Published),
            CancelledEvents = await eventsQuery.CountAsync(e => e.Status == EventStatus.Cancelled),
            TotalRegistrations = await regsQuery.CountAsync(),
            ConfirmedRegistrations = await regsQuery.CountAsync(r => r.Status == RegistrationStatus.Confirmed),
            CancelledRegistrations = await regsQuery.CountAsync(r => r.Status == RegistrationStatus.Cancelled),
            TotalAttendance = await attendanceQuery.CountAsync(),
            RegistrationsPerMonth = registrationsPerMonth,
            EventsPerCategory = eventsPerCategory
        };
    }

    public async Task<EventReportDto> GetEventReportAsync(int eventId, int organizerId)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Registrations)
            .ThenInclude(r => r.Participant)
            .Include(e => e.Registrations)
            .ThenInclude(r => r.Attendance)
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the organizer of this event can view its report.");
        }

        var confirmed = ev.Registrations.Where(r => r.Status == RegistrationStatus.Confirmed).ToList();
        var cancelledCount = ev.Registrations.Count(r => r.Status == RegistrationStatus.Cancelled);
        var attendedCount = confirmed.Count(r => r.Attendance != null);
        var attendanceRate = confirmed.Count == 0
            ? 0
            : Math.Round((double)attendedCount / confirmed.Count * 100.0, 2);

        var participants = ev.Registrations
            .OrderByDescending(r => r.RegisteredAt)
            .Select(r => new EventReportParticipantDto
            {
                RegistrationId = r.RegistrationId,
                RegistrationCode = r.RegistrationCode,
                ParticipantId = r.ParticipantId,
                ParticipantName = r.Participant.FullName,
                ParticipantEmail = r.Participant.Email,
                Status = r.Status.ToString(),
                RegisteredAt = r.RegisteredAt,
                CancelledAt = r.CancelledAt,
                IsCheckedIn = r.Attendance != null,
                CheckedInAt = r.Attendance?.CheckedInAt
            })
            .ToList();

        return new EventReportDto
        {
            EventId = ev.EventId,
            Title = ev.Title,
            CategoryName = ev.Category.CategoryName,
            Status = ev.Status.ToString(),
            StartDateTime = ev.StartDateTime,
            Capacity = ev.Capacity,
            RegisteredCount = confirmed.Count,
            AttendedCount = attendedCount,
            CancelledCount = cancelledCount,
            SeatsLeft = ev.Capacity - confirmed.Count,
            AttendanceRate = attendanceRate,
            Participants = participants
        };
    }
}
