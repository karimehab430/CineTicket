using System.Text;

namespace CineTicket.Api.Security;

public sealed class JwtSettings
{
    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public byte[] GetValidatedSigningKey()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException("Authentication:Jwt:Issuer and Audience must be configured.");
        }

        byte[] keyBytes;
        try
        {
            keyBytes = Convert.FromBase64String(SigningKey);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Authentication:Jwt:SigningKey must be a Base64-encoded random key.", exception);
        }

        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("Authentication:Jwt:SigningKey must decode to at least 256 bits.");
        }

        return keyBytes;
    }
}
