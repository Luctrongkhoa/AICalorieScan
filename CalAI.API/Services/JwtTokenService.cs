using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CalAI.Core.Models;
using Microsoft.IdentityModel.Tokens;

namespace CalAI.API.Services;

/// <summary>
/// Creates JWT access tokens for authenticated users.
/// </summary>
/// <param name="configuration">The application configuration.</param>
public sealed class JwtTokenService(IConfiguration configuration)
{
    /// <summary>
    /// Creates a signed JWT with a 30-day expiry.
    /// </summary>
    /// <param name="user">The user to create the token for.</param>
    /// <returns>The serialized JWT.</returns>
    public string CreateToken(User user)
    {
        var secret = configuration["Jwt:Secret"];

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException("JWT secret is not configured.");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name)
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
