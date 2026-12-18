using CineTicket.Web.Models;
using CineTicket.Web.Services.Authentication;

namespace CineTicket.Web.Services.Api;

public sealed class AuthApiClient(
    ApiRequestClient api,
    IAccessTokenStore tokenStore,
    CineTicketAuthenticationStateProvider authenticationState)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenStore.AccessToken))
        {
            return;
        }

        try
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            authenticationState.SetAuthenticatedUser(user);
        }
        catch
        {
            tokenStore.Clear();
            throw;
        }
    }

    public Task<AuthenticatedUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        api.GetAsync<AuthenticatedUserDto>("api/auth/me", cancellationToken);

    public Task<AuthenticatedUserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        AuthenticateAsync("api/auth/register", request, cancellationToken);

    public Task<AuthenticatedUserDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        AuthenticateAsync("api/auth/login", request, cancellationToken);

    public void Logout() => authenticationState.SignOut();

    private async Task<AuthenticatedUserDto> AuthenticateAsync(
        string endpoint,
        object request,
        CancellationToken cancellationToken)
    {
        var response = await api.PostAsync<AuthenticationResponse>(endpoint, request, cancellationToken);
        tokenStore.Set(response.AccessToken);
        try
        {
            var user = await GetCurrentUserAsync(cancellationToken);
            authenticationState.SetAuthenticatedUser(user);
            return user;
        }
        catch
        {
            tokenStore.Clear();
            throw;
        }
    }
}
