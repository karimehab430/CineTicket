using CineTicket.Application.Auth.Dtos;

namespace CineTicket.Application.Auth.Interfaces;

public interface IAuthenticationService
{
    Task<AuthenticationResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthenticationResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthenticatedUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
