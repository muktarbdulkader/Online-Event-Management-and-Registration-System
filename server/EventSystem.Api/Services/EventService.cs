using EventSystem.Api.Data;
using EventSystem.Api.DTOs.Events;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Services;

public class EventService : IEventService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IActivityLogService _activityLogService;

    public EventService(
        AppDbContext context,
        INotificationService notificationService,
        IActivityLogService activityLogService)
    {
        _context = context;
        _notificationService = notificationService;
        _activityLogService = activityLogService;
    }

    public async Task<PagedResult<EventDto>> GetPublishedEventsAsync(EventFilterDto filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _context.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var term = filter.Title.Trim();
            query = query.Where(e => e.Title.Contains(term));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Date.HasValue)
        {
            var startOfDay = filter.Date.Value.Date;
            var endOfDay = startOfDay.AddDays(1);
            query = query.Where(e => e.StartDateTime >= startOfDay && e.StartDateTime < endOfDay);
        }

        if (!string.IsNullOrWhiteSpace(filter.Location))
        {
            var loc = filter.Location.Trim();
            query = query.Where(e => e.Location.Contains(loc));
        }

        var totalCount = await query.CountAsync();
        var now = DateTime.UtcNow;

        var items = await query
            .OrderBy(e => e.StartDateTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventDto
            {
                EventId = e.EventId,
                OrganizerId = e.OrganizerId,
                OrganizerName = e.Organizer.FullName,
                CategoryId = e.CategoryId,
                CategoryName = e.Category.CategoryName,
                Title = e.Title,
                Description = e.Description,
                Location = e.Location,
                StartDateTime = e.StartDateTime,
                EndDateTime = e.EndDateTime,
                Capacity = e.Capacity,
                ConfirmedCount = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                SeatsLeft = e.Capacity - e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                RegistrationDeadline = e.RegistrationDeadline,
                IsRegistrationOpen = e.Status == EventStatus.Published
                                     && now < e.RegistrationDeadline
                                     && e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed) < e.Capacity,
                Status = e.Status.ToString(),
                RejectionReason = e.RejectionReason,
                ReviewedBy = e.ReviewedBy,
                ReviewedByName = e.Reviewer != null ? e.Reviewer.FullName : null,
                ReviewedAt = e.ReviewedAt,
                PublishedAt = e.PublishedAt,
                CancelledAt = e.CancelledAt,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<EventDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EventDto> GetEventByIdAsync(int eventId, int currentUserId, string currentRole)
    {
        var ev = await LoadEventWithDetailsAsync(eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        var isAdmin = string.Equals(currentRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase);
        var isOwner = ev.OrganizerId == currentUserId;

        if (!isAdmin && !isOwner && ev.Status != EventStatus.Published)
        {
            throw new ForbiddenException("You do not have permission to view this event.");
        }

        return MapToDto(ev);
    }

    public async Task<IReadOnlyList<EventDto>> GetMyEventsAsync(int organizerId)
    {
        var now = DateTime.UtcNow;
        return await _context.Events
            .AsNoTracking()
            .Where(e => e.OrganizerId == organizerId)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new EventDto
            {
                EventId = e.EventId,
                OrganizerId = e.OrganizerId,
                OrganizerName = e.Organizer.FullName,
                CategoryId = e.CategoryId,
                CategoryName = e.Category.CategoryName,
                Title = e.Title,
                Description = e.Description,
                Location = e.Location,
                StartDateTime = e.StartDateTime,
                EndDateTime = e.EndDateTime,
                Capacity = e.Capacity,
                ConfirmedCount = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                SeatsLeft = e.Capacity - e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                RegistrationDeadline = e.RegistrationDeadline,
                IsRegistrationOpen = e.Status == EventStatus.Published
                                     && now < e.RegistrationDeadline
                                     && e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed) < e.Capacity,
                Status = e.Status.ToString(),
                RejectionReason = e.RejectionReason,
                ReviewedBy = e.ReviewedBy,
                ReviewedByName = e.Reviewer != null ? e.Reviewer.FullName : null,
                ReviewedAt = e.ReviewedAt,
                PublishedAt = e.PublishedAt,
                CancelledAt = e.CancelledAt,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<EventDto> CreateEventAsync(int organizerId, EventCreateDto dto)
    {
        var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryId == dto.CategoryId);
        if (!categoryExists)
        {
            throw new ValidationException("categoryId", "The selected category does not exist.");
        }

        var startUtc = NormalizeToUtc(dto.StartDateTime);
        var deadlineUtc = NormalizeToUtc(dto.RegistrationDeadline);
        DateTime? endUtc = dto.EndDateTime.HasValue ? NormalizeToUtc(dto.EndDateTime.Value) : null;

        ValidateEventDatesAndCapacity(startUtc, endUtc, deadlineUtc, dto.Capacity, validateStartInFuture: true);

        var ev = new Event
        {
            OrganizerId = organizerId,
            CategoryId = dto.CategoryId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Location = dto.Location.Trim(),
            StartDateTime = startUtc,
            EndDateTime = endUtc,
            Capacity = dto.Capacity,
            RegistrationDeadline = deadlineUtc,
            Status = EventStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Events.Add(ev);
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(organizerId, "Event created", $"Created event '{ev.Title}' (ID {ev.EventId}) with status Pending.");

        var loaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(loaded!);
    }

    public async Task<EventDto> UpdateEventAsync(int eventId, int organizerId, EventUpdateDto dto)
    {
        var ev = await _context.Events
            .Include(e => e.Organizer)
            .Include(e => e.Reviewer)
            .Include(e => e.Category)
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the organizer who created this event can update it.");
        }

        if (ev.Status == EventStatus.Cancelled)
        {
            throw new BusinessRuleException("Cancelled events cannot be edited.", StatusCodes.Status409Conflict);
        }

        var confirmedCount = ev.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);

        var newStart = dto.StartDateTime.HasValue ? NormalizeToUtc(dto.StartDateTime.Value) : ev.StartDateTime;
        var newEnd = dto.EndDateTime.HasValue ? NormalizeToUtc(dto.EndDateTime.Value) : ev.EndDateTime;
        var newDeadline = dto.RegistrationDeadline.HasValue ? NormalizeToUtc(dto.RegistrationDeadline.Value) : ev.RegistrationDeadline;
        var startChanged = dto.StartDateTime.HasValue && newStart != ev.StartDateTime;

        ValidateEventDatesAndCapacity(newStart, newEnd, newDeadline, dto.Capacity, validateStartInFuture: startChanged);

        if (ev.Status == EventStatus.Published)
        {
            if (!string.IsNullOrWhiteSpace(dto.Title) && dto.Title.Trim() != ev.Title)
            {
                throw new BusinessRuleException("Title cannot be changed for a published event.");
            }

            if (dto.CategoryId.HasValue && dto.CategoryId.Value != ev.CategoryId)
            {
                throw new BusinessRuleException("Category cannot be changed for a published event.");
            }

            if (dto.Capacity < confirmedCount)
            {
                throw new BusinessRuleException(
                    $"Capacity cannot be reduced below the current confirmed registration count ({confirmedCount}).");
            }

            ev.Description = dto.Description.Trim();
            ev.Location = dto.Location.Trim();
            ev.StartDateTime = newStart;
            ev.EndDateTime = newEnd;
            ev.RegistrationDeadline = newDeadline;
            ev.Capacity = dto.Capacity;

            await _context.SaveChangesAsync();

            var participantIds = ev.Registrations
                .Where(r => r.Status == RegistrationStatus.Confirmed)
                .Select(r => r.ParticipantId)
                .ToList();

            if (participantIds.Count > 0)
            {
                await _notificationService.CreateManyAsync(
                    participantIds,
                    NotificationType.EventUpdated,
                    $"The event '{ev.Title}' has been updated. Please review the latest event details.");
            }

            await _activityLogService.LogAsync(organizerId, "Event updated", $"Updated published event '{ev.Title}' (ID {ev.EventId}).");
        }
        else
        {
            if (dto.CategoryId.HasValue && dto.CategoryId.Value != ev.CategoryId)
            {
                var categoryExists = await _context.Categories.AnyAsync(c => c.CategoryId == dto.CategoryId.Value);
                if (!categoryExists)
                {
                    throw new ValidationException("categoryId", "The selected category does not exist.");
                }

                ev.CategoryId = dto.CategoryId.Value;
            }

            if (!string.IsNullOrWhiteSpace(dto.Title))
            {
                ev.Title = dto.Title.Trim();
            }

            ev.Description = dto.Description.Trim();
            ev.Location = dto.Location.Trim();
            ev.StartDateTime = newStart;
            ev.EndDateTime = newEnd;
            ev.RegistrationDeadline = newDeadline;
            ev.Capacity = dto.Capacity;

            var resubmitted = false;
            if (ev.Status == EventStatus.Rejected)
            {
                ev.Status = EventStatus.Pending;
                ev.RejectionReason = null;
                ev.ReviewedBy = null;
                ev.ReviewedAt = null;
                resubmitted = true;
            }

            await _context.SaveChangesAsync();

            var action = resubmitted ? "Event resubmitted" : "Event updated";
            await _activityLogService.LogAsync(organizerId, action, $"{action}: '{ev.Title}' (ID {ev.EventId}).");
        }

        var reloaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(reloaded!);
    }

    public async Task<EventDto> PublishEventAsync(int eventId, int organizerId)
    {
        var ev = await _context.Events
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.OrganizerId != organizerId)
        {
            throw new ForbiddenException("Only the organizer who created this event can publish it.");
        }

        if (ev.Status != EventStatus.Approved)
        {
            throw new BusinessRuleException(
                $"Only Approved events can be published. Current status is '{ev.Status}'.",
                StatusCodes.Status409Conflict);
        }

        ev.Status = EventStatus.Published;
        ev.PublishedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _activityLogService.LogAsync(organizerId, "Event published", $"Published event '{ev.Title}' (ID {ev.EventId}).");

        var loaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(loaded!);
    }

    public async Task<EventDto> CancelEventAsync(int eventId, int currentUserId, string currentRole)
    {
        var ev = await _context.Events
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        var isAdmin = string.Equals(currentRole, Roles.Administrator, StringComparison.OrdinalIgnoreCase);
        if (!isAdmin && ev.OrganizerId != currentUserId)
        {
            throw new ForbiddenException("Only the event owner or an administrator can cancel this event.");
        }

        if (ev.Status is not (EventStatus.Pending or EventStatus.Approved or EventStatus.Published))
        {
            throw new BusinessRuleException(
                $"Cannot cancel an event with status '{ev.Status}'.",
                StatusCodes.Status409Conflict);
        }

        ev.Status = EventStatus.Cancelled;
        ev.CancelledAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var participantIds = ev.Registrations
            .Where(r => r.Status == RegistrationStatus.Confirmed)
            .Select(r => r.ParticipantId)
            .ToList();

        if (participantIds.Count > 0)
        {
            await _notificationService.CreateManyAsync(
                participantIds,
                NotificationType.EventCancelled,
                $"The event '{ev.Title}' has been cancelled.");
        }

        await _activityLogService.LogAsync(currentUserId, "Event cancelled", $"Cancelled event '{ev.Title}' (ID {ev.EventId}).");

        var loaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(loaded!);
    }

    public async Task<PagedResult<EventDto>> GetAdminEventsAsync(AdminEventFilterDto filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = _context.Events.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            Enum.TryParse<EventStatus>(filter.Status.Trim(), ignoreCase: true, out var statusEnum))
        {
            query = query.Where(e => e.Status == statusEnum);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(e =>
                e.Title.Contains(term) ||
                e.Location.Contains(term) ||
                e.Organizer.FullName.Contains(term));
        }

        var totalCount = await query.CountAsync();
        var now = DateTime.UtcNow;

        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventDto
            {
                EventId = e.EventId,
                OrganizerId = e.OrganizerId,
                OrganizerName = e.Organizer.FullName,
                CategoryId = e.CategoryId,
                CategoryName = e.Category.CategoryName,
                Title = e.Title,
                Description = e.Description,
                Location = e.Location,
                StartDateTime = e.StartDateTime,
                EndDateTime = e.EndDateTime,
                Capacity = e.Capacity,
                ConfirmedCount = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                SeatsLeft = e.Capacity - e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                RegistrationDeadline = e.RegistrationDeadline,
                IsRegistrationOpen = e.Status == EventStatus.Published
                                     && now < e.RegistrationDeadline
                                     && e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed) < e.Capacity,
                Status = e.Status.ToString(),
                RejectionReason = e.RejectionReason,
                ReviewedBy = e.ReviewedBy,
                ReviewedByName = e.Reviewer != null ? e.Reviewer.FullName : null,
                ReviewedAt = e.ReviewedAt,
                PublishedAt = e.PublishedAt,
                CancelledAt = e.CancelledAt,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<EventDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IReadOnlyList<EventDto>> GetPendingEventsAsync()
    {
        var result = await GetAdminEventsAsync(new AdminEventFilterDto
        {
            Status = nameof(EventStatus.Pending),
            Page = 1,
            PageSize = 100
        });
        return result.Items;
    }

    public async Task<EventDto> ApproveEventAsync(int eventId, int adminUserId)
    {
        var ev = await _context.Events
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.Status != EventStatus.Pending)
        {
            throw new BusinessRuleException(
                $"Only Pending events can be approved. Current status is '{ev.Status}'.",
                StatusCodes.Status409Conflict);
        }

        ev.Status = EventStatus.Approved;
        ev.ReviewedBy = adminUserId;
        ev.ReviewedAt = DateTime.UtcNow;
        ev.RejectionReason = null;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            ev.OrganizerId,
            NotificationType.EventApproved,
            $"Your event '{ev.Title}' has been approved and is ready to publish.");

        await _activityLogService.LogAsync(adminUserId, "Event approved", $"Approved event '{ev.Title}' (ID {ev.EventId}).");

        var loaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(loaded!);
    }

    public async Task<EventDto> RejectEventAsync(int eventId, int adminUserId, RejectEventDto dto)
    {
        var reason = dto.Reason.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ValidationException("reason", "Rejection reason is required.");
        }

        if (reason.Length > 300)
        {
            throw new ValidationException("reason", "Rejection reason cannot exceed 300 characters.");
        }

        var ev = await _context.Events
            .FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (ev.Status != EventStatus.Pending)
        {
            throw new BusinessRuleException(
                $"Only Pending events can be rejected. Current status is '{ev.Status}'.",
                StatusCodes.Status409Conflict);
        }

        ev.Status = EventStatus.Rejected;
        ev.RejectionReason = reason;
        ev.ReviewedBy = adminUserId;
        ev.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            ev.OrganizerId,
            NotificationType.EventRejected,
            $"Your event '{ev.Title}' was rejected. Reason: {reason}");

        await _activityLogService.LogAsync(adminUserId, "Event rejected", $"Rejected event '{ev.Title}' (ID {ev.EventId}). Reason: {reason}");

        var loaded = await LoadEventWithDetailsAsync(ev.EventId);
        return MapToDto(loaded!);
    }

    private async Task<Event?> LoadEventWithDetailsAsync(int eventId)
    {
        return await _context.Events
            .AsNoTracking()
            .Include(e => e.Organizer)
            .Include(e => e.Reviewer)
            .Include(e => e.Category)
            .Include(e => e.Registrations)
            .FirstOrDefaultAsync(e => e.EventId == eventId);
    }

    private static EventDto MapToDto(Event e)
    {
        var confirmedCount = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
        var seatsLeft = e.Capacity - confirmedCount;
        var now = DateTime.UtcNow;

        return new EventDto
        {
            EventId = e.EventId,
            OrganizerId = e.OrganizerId,
            OrganizerName = e.Organizer.FullName,
            CategoryId = e.CategoryId,
            CategoryName = e.Category.CategoryName,
            Title = e.Title,
            Description = e.Description,
            Location = e.Location,
            StartDateTime = e.StartDateTime,
            EndDateTime = e.EndDateTime,
            Capacity = e.Capacity,
            ConfirmedCount = confirmedCount,
            SeatsLeft = seatsLeft,
            RegistrationDeadline = e.RegistrationDeadline,
            IsRegistrationOpen = e.Status == EventStatus.Published && now < e.RegistrationDeadline && seatsLeft > 0,
            Status = e.Status.ToString(),
            RejectionReason = e.RejectionReason,
            ReviewedBy = e.ReviewedBy,
            ReviewedByName = e.Reviewer?.FullName,
            ReviewedAt = e.ReviewedAt,
            PublishedAt = e.PublishedAt,
            CancelledAt = e.CancelledAt,
            CreatedAt = e.CreatedAt
        };
    }

    private static void ValidateEventDatesAndCapacity(
        DateTime startUtc,
        DateTime? endUtc,
        DateTime deadlineUtc,
        int capacity,
        bool validateStartInFuture)
    {
        var errors = new Dictionary<string, string[]>();

        if (capacity <= 0)
        {
            errors["capacity"] = new[] { "Capacity must be a positive integer." };
        }

        if (validateStartInFuture && startUtc <= DateTime.UtcNow)
        {
            errors["startDateTime"] = new[] { "Event start date and time must be in the future." };
        }

        if (deadlineUtc >= startUtc)
        {
            errors["registrationDeadline"] = new[] { "Registration deadline must be before the event start date and time." };
        }

        if (endUtc.HasValue && endUtc.Value <= startUtc)
        {
            errors["endDateTime"] = new[] { "End date and time must be after the start date and time." };
        }

        if (errors.Count > 0)
        {
            throw new ValidationException("Event validation failed.", errors);
        }
    }

    private static DateTime NormalizeToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
