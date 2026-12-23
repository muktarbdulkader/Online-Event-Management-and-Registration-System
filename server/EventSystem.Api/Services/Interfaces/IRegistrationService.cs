using EventSystem.Api.DTOs.Registrations;

namespace EventSystem.Api.Services.Interfaces;

public interface IRegistrationService
{
    Task<RegistrationDto> RegisterAsync(int eventId, int participantId);
    Task<IReadOnlyList<RegistrationDto>> GetMyRegistrationsAsync(int participantId);
    Task<TicketDto> GetTicketAsync(int registrationId, int participantId);
    Task<RegistrationDto> CancelRegistrationAsync(int registrationId, int participantId);
    Task<IReadOnlyList<RegistrationDto>> GetEventRegistrationsAsync(int eventId, int organizerId, string? search);
}
