using System.Data;
using System.Security.Cryptography;
using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Registrations;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class RegistrationService : IRegistrationService
{
    private const string CodeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int MaxCodeRetries = 5;

    private readonly AppDbContext _context;
    private readonly IQrCodeService _qrCodeService;
    private readonly INotificationService _notificationService;
    private readonly IActivityLogService _activityLogService;

    public RegistrationService(
        AppDbContext context,
        IQrCodeService qrCodeService,
        INotificationService notificationService,
        IActivityLogService activityLogService)
    {
        _context = context;
        _qrCodeService = qrCodeService;
        _notificationService = notificationService;
        _activityLogService = activityLogService;
    }

    public async Task<RegistrationDto> RegisterAsync(int eventId, int participantId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var ev = await _context.Events
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.Status == EventStatus.Cancelled)
        {
            throw new BusinessRuleException("This event has been cancelled and no longer accepts registrations.");
        }

        if (ev.Status != EventStatus.Published)
        {
            throw new BusinessRuleException("Only published events accept registrations.");
        }

        var now = DateTime.UtcNow;
        if (now >= ev.RegistrationDeadline)
        {
            throw new BusinessRuleException("The registration deadline for this event has passed.");
        }

        var alreadyRegistered = await _context.Registrations
            .AnyAsync(r => r.EventId == eventId
                           && r.ParticipantId == participantId
                           && r.Status == RegistrationStatus.Confirmed);

        if (alreadyRegistered)
        {
            throw new ConflictException("You already have a confirmed registration for this event.");
        }

        var confirmedCount = await _context.Registrations
            .CountAsync(r => r.EventId == eventId && r.Status == RegistrationStatus.Confirmed);

        if (confirmedCount >= ev.Capacity)
        {
            throw new BusinessRuleException("This event has reached its maximum capacity.", StatusCodes.Status409Conflict);
        }

        Registration? registration = null;
        for (var attempt = 0; attempt < MaxCodeRetries; attempt++)
        {
            var code = GenerateRegistrationCode(now.Year, ev.EventId);
            var codeExists = await _context.Registrations.AnyAsync(r => r.RegistrationCode == code);
            if (codeExists)
            {
                continue;
            }

            registration = new Registration
            {
                RegistrationCode = code,
                EventId = ev.EventId,
                ParticipantId = participantId,
                Status = RegistrationStatus.Confirmed,
                RegisteredAt = now
            };
            _context.Registrations.Add(registration);
            break;
        }

        if (registration is null)
        {
            throw new ConflictException("Could not generate a unique registration code. Please try again.");
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        await _notificationService.CreateAsync(
            participantId,
            NotificationType.RegistrationConfirmed,
            $"Your registration for '{ev.Title}' is confirmed. Code: {registration.RegistrationCode}");

        await _activityLogService.LogAsync(
            participantId,
            "Registration created",
            $"Registered for event '{ev.Title}' (ID {ev.EventId}). Code: {registration.RegistrationCode}");

        var loaded = await LoadRegistrationAsync(registration.RegistrationId);
        return MapToDto(loaded!);
    }

    public async Task<IReadOnlyList<RegistrationDto>> GetMyRegistrationsAsync(int participantId)
    {
        return await _context.Registrations
            .AsNoTracking()
            .Where(r => r.ParticipantId == participantId)
            .OrderByDescending(r => r.RegisteredAt)
            .Select(r => new RegistrationDto
            {
                RegistrationId = r.RegistrationId,
                RegistrationCode = r.RegistrationCode,
                EventId = r.EventId,
                EventTitle = r.Event.Title,
                EventLocation = r.Event.Location,
                EventStartDateTime = r.Event.StartDateTime,
                EventEndDateTime = r.Event.EndDateTime,
                EventStatus = r.Event.Status.ToString(),
                CategoryName = r.Event.Category.CategoryName,
                ParticipantId = r.ParticipantId,
                ParticipantName = r.Participant.FullName,
                ParticipantEmail = r.Participant.Email,
                Status = r.Status.ToString(),
                RegisteredAt = r.RegisteredAt,
                CancelledAt = r.CancelledAt,
                IsCheckedIn = r.Attendance != null,
                CheckedInAt = r.Attendance != null ? r.Attendance.CheckedInAt : null
            })
            .ToListAsync();
    }

    public async Task<TicketDto> GetTicketAsync(int registrationId, int participantId)
    {
        var reg = await LoadRegistrationAsync(registrationId)
            ?? throw new NotFoundException($"Registration with ID {registrationId} was not found.");

        if (reg.ParticipantId != participantId)
        {
            throw new ForbiddenException("You can only view your own registration ticket.");
        }

        var qrBase64 = _qrCodeService.GeneratePngBase64(reg.RegistrationCode);

        return new TicketDto
        {
            RegistrationId = reg.RegistrationId,
            RegistrationCode = reg.RegistrationCode,
            Status = reg.Status.ToString(),
            RegisteredAt = reg.RegisteredAt,
            EventId = reg.EventId,
            EventTitle = reg.Event.Title,
            EventLocation = reg.Event.Location,
            EventStartDateTime = reg.Event.StartDateTime,
            EventEndDateTime = reg.Event.EndDateTime,
            EventStatus = reg.Event.Status.ToString(),
            CategoryName = reg.Event.Category.CategoryName,
            ParticipantName = reg.Participant.FullName,
            ParticipantEmail = reg.Participant.Email,
            QrCodeBase64 = qrBase64,
            IsCheckedIn = reg.Attendance != null,
            CheckedInAt = reg.Attendance?.CheckedInAt
        };
    }

    public async Task<RegistrationDto> CancelRegistrationAsync(int registrationId, int participantId)
    {
        var reg = await _context.Registrations
            .Include(r => r.Event)
            .ThenInclude(e => e.Category)
            .Include(r => r.Participant)
            .Include(r => r.Attendance)
            .FirstOrDefaultAsync(r => r.RegistrationId == registrationId)
            ?? throw new NotFoundException($"Registration with ID {registrationId} was not found.");

        if (reg.ParticipantId != participantId)
        {
            throw new ForbiddenException("You can only cancel your own registration.");
        }

        if (reg.Status != RegistrationStatus.Confirmed)
        {
            throw new BusinessRuleException("This registration is already cancelled.", StatusCodes.Status409Conflict);
        }

        if (reg.Event.StartDateTime <= DateTime.UtcNow)
        {
            throw new BusinessRuleException("You cannot cancel a registration after the event has started.");
        }

        reg.Status = RegistrationStatus.Cancelled;
        reg.CancelledAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(
            participantId,
            "Registration cancelled",
            $"Cancelled registration {reg.RegistrationCode} for event '{reg.Event.Title}' (ID {reg.EventId}).");

        return MapToDto(reg);
    }

    public async Task<IReadOnlyList<RegistrationDto>> GetEventRegistrationsAsync(int eventId, int organizerId, string? search)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the event organizer can view this event's registrations.");
        }

        var query = _context.Registrations
            .AsNoTracking()
            .Where(r => r.EventId == eventId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                r.RegistrationCode.Contains(term) ||
                r.Participant.FullName.Contains(term) ||
                r.Participant.Email.Contains(term));
        }

        return await query
            .OrderByDescending(r => r.RegisteredAt)
            .Select(r => new RegistrationDto
            {
                RegistrationId = r.RegistrationId,
                RegistrationCode = r.RegistrationCode,
                EventId = r.EventId,
                EventTitle = r.Event.Title,
                EventLocation = r.Event.Location,
                EventStartDateTime = r.Event.StartDateTime,
                EventEndDateTime = r.Event.EndDateTime,
                EventStatus = r.Event.Status.ToString(),
                CategoryName = r.Event.Category.CategoryName,
                ParticipantId = r.ParticipantId,
                ParticipantName = r.Participant.FullName,
                ParticipantEmail = r.Participant.Email,
                Status = r.Status.ToString(),
                RegisteredAt = r.RegisteredAt,
                CancelledAt = r.CancelledAt,
                IsCheckedIn = r.Attendance != null,
                CheckedInAt = r.Attendance != null ? r.Attendance.CheckedInAt : null
            })
            .ToListAsync();
    }

    private async Task<Registration?> LoadRegistrationAsync(int registrationId)
    {
        return await _context.Registrations
            .AsNoTracking()
            .Include(r => r.Event)
            .ThenInclude(e => e.Category)
            .Include(r => r.Participant)
            .Include(r => r.Attendance)
            .FirstOrDefaultAsync(r => r.RegistrationId == registrationId);
    }

    private static RegistrationDto MapToDto(Registration r) => new()
    {
        RegistrationId = r.RegistrationId,
        RegistrationCode = r.RegistrationCode,
        EventId = r.EventId,
        EventTitle = r.Event.Title,
        EventLocation = r.Event.Location,
        EventStartDateTime = r.Event.StartDateTime,
        EventEndDateTime = r.Event.EndDateTime,
        EventStatus = r.Event.Status.ToString(),
        CategoryName = r.Event.Category.CategoryName,
        ParticipantId = r.ParticipantId,
        ParticipantName = r.Participant.FullName,
        ParticipantEmail = r.Participant.Email,
        Status = r.Status.ToString(),
        RegisteredAt = r.RegisteredAt,
        CancelledAt = r.CancelledAt,
        IsCheckedIn = r.Attendance != null,
        CheckedInAt = r.Attendance?.CheckedInAt
    };

    private static string GenerateRegistrationCode(int year, int eventId)
    {
        Span<char> suffix = stackalloc char[5];
        for (var i = 0; i < suffix.Length; i++)
        {
            suffix[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        }

        return $"EVT-{year}-{eventId:D4}-{new string(suffix)}";
    }
}
