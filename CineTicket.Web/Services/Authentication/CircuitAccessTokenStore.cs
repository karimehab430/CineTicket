namespace CineTicket.Web.Services.Authentication;

public sealed class CircuitAccessTokenStore : IAccessTokenStore
{
    public string? AccessToken { get; private set; }

    public event Action? Changed;

    public void Set(string token)
    {
        AccessToken = token;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (AccessToken is null)
        {
            return;
        }

        AccessToken = null;
        Changed?.Invoke();
    }
}
