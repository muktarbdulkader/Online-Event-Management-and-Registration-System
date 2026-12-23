using System.Security.Claims;
using EventSystem.Api.Exceptions;

namespace EventSystem.Api.Helpers;

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst("userId")?.Value
                    ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(value, out var userId))
        {
            throw new UnauthorizedException("Invalid or missing user identifier in token.");
        }

        return userId;
    }

    public static string GetUserEmail(this ClaimsPrincipal user)
        => user.FindFirst("email")?.Value
           ?? user.FindFirst(ClaimTypes.Email)?.Value
           ?? string.Empty;

    public static string GetUserRole(this ClaimsPrincipal user)
        => user.FindFirst("role")?.Value
           ?? user.FindFirst(ClaimTypes.Role)?.Value
           ?? string.Empty;

    public static string GetUserFullName(this ClaimsPrincipal user)
        => user.FindFirst("fullName")?.Value
           ?? user.FindFirst(ClaimTypes.Name)?.Value
           ?? string.Empty;
}
