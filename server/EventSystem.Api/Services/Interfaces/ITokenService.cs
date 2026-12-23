using EventSystem.Api.Models;

namespace EventSystem.Api.Services.Interfaces;

public interface ITokenService
{
    string GenerateToken(User user);
    DateTime GetExpirationUtc();
}
