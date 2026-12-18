using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CineTicket.Application.Auth.Dtos;
using CineTicket.Application.Auth.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace CineTicket.Api.Security;

public sealed class JwtAccessTokenGenerator(JwtSettings settings) : IAccessTokenGenerator
{
    public IssuedAccessToken Issue(Guid userId, string email, IReadOnlyCollection<string> roles)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(15);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(settings.GetValidatedSigningKey()),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new IssuedAccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
