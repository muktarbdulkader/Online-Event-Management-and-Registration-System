using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Attendance;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class AttendanceService : IAttendanceService
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLogService;

    public AttendanceService(AppDbContext context, IActivityLogService activityLogService)
    {
        _context = context;
        _activityLogService = activityLogService;
    }

    public async Task<AttendanceDto> CheckInAsync(int organizerId, CheckInDto dto)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EventId == dto.EventId)
            ?? throw new NotFoundException($"Event with ID {dto.EventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the organizer of this event can check in attendees.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            throw new BusinessRuleException("Cannot check in attendees for a cancelled event.");
        }

        var code = dto.RegistrationCode.Trim().ToUpperInvariant();
        var reg = await _context.Registrations
            .Include(r => r.Event)
            .Include(r => r.Participant)
            .Include(r => r.Attendance)
            .FirstOrDefaultAsync(r => r.RegistrationCode.ToUpper() == code)
            ?? throw new NotFoundException($"Registration code '{code}' was not found.");

        if (reg.EventId != dto.EventId)
        {
            throw new BusinessRuleException("This registration ticket belongs to a different event.");
        }

        if (reg.Status != RegistrationStatus.Confirmed)
        {
            throw new BusinessRuleException("Cannot check in a cancelled registration.");
        }

        if (reg.Attendance is not null)
        {
            throw new ConflictException(
                $"This ticket was already checked in at {reg.Attendance.CheckedInAt:yyyy-MM-dd HH:mm:ss} UTC.");
        }

        var attendance = new Attendance
        {
            RegistrationId = reg.RegistrationId,
            CheckedInAt = DateTime.UtcNow
        };

        _context.Attendance.Add(attendance);
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(
            organizerId,
            "Attendee checked in",
            $"Checked in {reg.Participant.FullName} ({reg.RegistrationCode}) for event '{ev.Title}' (ID {ev.EventId}).");

        return new AttendanceDto
        {
            AttendanceId = attendance.AttendanceId,
            RegistrationId = reg.RegistrationId,
            RegistrationCode = reg.RegistrationCode,
            EventId = reg.EventId,
            EventTitle = reg.Event.Title,
            ParticipantId = reg.ParticipantId,
            ParticipantName = reg.Participant.FullName,
            ParticipantEmail = reg.Participant.Email,
            CheckedInAt = attendance.CheckedInAt
        };
    }

    public async Task<IReadOnlyList<AttendanceDto>> GetEventAttendanceAsync(int eventId, int organizerId)
    {
        var ev = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the organizer of this event can view its attendance list.");
        }

        return await _context.Attendance
            .AsNoTracking()
            .Where(a => a.Registration.EventId == eventId)
            .OrderByDescending(a => a.CheckedInAt)
            .Select(a => new AttendanceDto
            {
                AttendanceId = a.AttendanceId,
                RegistrationId = a.RegistrationId,
                RegistrationCode = a.Registration.RegistrationCode,
                EventId = a.Registration.EventId,
                EventTitle = a.Registration.Event.Title,
                ParticipantId = a.Registration.ParticipantId,
                ParticipantName = a.Registration.Participant.FullName,
                ParticipantEmail = a.Registration.Participant.Email,
                CheckedInAt = a.CheckedInAt
            })
            .ToListAsync();
    }
}
