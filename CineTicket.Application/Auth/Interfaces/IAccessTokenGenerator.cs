using CineTicket.Application.Auth.Dtos;

namespace CineTicket.Application.Auth.Interfaces;

public interface IAccessTokenGenerator
{
    IssuedAccessToken Issue(Guid userId, string email, IReadOnlyCollection<string> roles);
}
