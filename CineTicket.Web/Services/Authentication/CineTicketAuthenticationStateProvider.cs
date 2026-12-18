using System.Security.Claims;
using CineTicket.Web.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace CineTicket.Web.Services.Authentication;

public sealed class CineTicketAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly IAccessTokenStore _tokenStore;
    private AuthenticatedUserDto? _user;

    public CineTicketAuthenticationStateProvider(IAccessTokenStore tokenStore)
    {
        _tokenStore = tokenStore;
        _tokenStore.Changed += OnTokenChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(CreatePrincipal(_user)));

    public void SetAuthenticatedUser(AuthenticatedUserDto user)
    {
        _user = user;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void SignOut()
    {
        _user = null;
        _tokenStore.Clear();
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void Dispose() => _tokenStore.Changed -= OnTokenChanged;

    private void OnTokenChanged()
    {
        if (_tokenStore.AccessToken is null)
        {
            _user = null;
        }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private static ClaimsPrincipal CreatePrincipal(AuthenticatedUserDto? user)
    {
        if (user is null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Email, user.Email)
        };
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "CineTicketBearer"));
    }
}
