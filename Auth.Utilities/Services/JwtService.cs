using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Auth.Utilities.Configuration;
using Auth.Utilities.Interfaces;
using Auth.Utilities.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Auth.Utilities.Services;

public class JwtService : IJwtService
{
    private readonly JwtSettings _settings;

    public JwtService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;

        if (string.IsNullOrWhiteSpace(_settings.Key) || _settings.Key.Length < 32)
            throw new InvalidOperationException("JWT key must be configured and at least 32 characters long.");
        if (string.IsNullOrWhiteSpace(_settings.Issuer))
            throw new InvalidOperationException("JWT issuer must be configured.");
        if (string.IsNullOrWhiteSpace(_settings.Audience))
            throw new InvalidOperationException("JWT audience must be configured.");
        if (_settings.ExpiryMinutes <= 0)
            throw new InvalidOperationException("JWT expiry minutes must be greater than zero.");
    }

    public TokenResult GenerateToken(TokenSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, subject.Email),
            new Claim(JwtRegisteredClaimNames.UniqueName, subject.UserName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, subject.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        return new TokenResult(tokenString, expiresAt);
    }
}
