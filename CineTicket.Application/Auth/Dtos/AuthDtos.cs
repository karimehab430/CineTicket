namespace CineTicket.Application.Auth.Dtos;

public sealed record RegisterRequest(string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthenticationResponse(
    Guid UserId,
    string Email,
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);

public sealed record AuthenticatedUserDto(
    Guid Id,
    string Email,
    IReadOnlyList<string> Roles);

public sealed record IssuedAccessToken(string Value, DateTimeOffset ExpiresAtUtc);
