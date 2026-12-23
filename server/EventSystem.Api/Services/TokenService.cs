using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventSystem.Api.Models;
using EventSystem.Api.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace EventSystem.Api.Services;

public class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private const int ExpirationHours = 8;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(User user)
    {
        var key = _configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("JWT signing key (Jwt:Key) is not configured.");
        }

        var issuer = _configuration["Jwt:Issuer"] ?? "EventSystem.Api";
        var audience = _configuration["Jwt:Audience"] ?? "EventSystem.Client";

        var claims = new List<Claim>
        {
            new("userId", user.UserId.ToString()),
            new("email", user.Email),
            new("role", user.Role.RoleName.ToString()),
            new("fullName", user.FullName),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.RoleName.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: GetExpirationUtc(),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public DateTime GetExpirationUtc() => DateTime.UtcNow.AddHours(ExpirationHours);
}
