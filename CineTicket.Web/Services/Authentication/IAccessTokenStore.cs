namespace CineTicket.Web.Services.Authentication;

public interface IAccessTokenStore
{
    string? AccessToken { get; }
    event Action? Changed;
    void Set(string token);
    void Clear();
}
