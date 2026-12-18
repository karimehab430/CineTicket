using System.Security.Claims;
using CineTicket.Application.Auth.Dtos;
using CineTicket.Application.Auth.Interfaces;

namespace CineTicket.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").WithTags("Authentication");

        auth.MapPost("/register", async (
            RegisterRequest request,
            IAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.RegisterAsync(request, cancellationToken);
            return Results.Created("/api/auth/me", result);
        })
            .AllowAnonymous()
            .WithName("Register")
            .WithSummary("Register a customer account and return a short-lived access token");

        auth.MapPost("/login", async (
            LoginRequest request,
            IAuthenticationService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.LoginAsync(request, cancellationToken)))
            .AllowAnonymous()
            .WithName("Login")
            .WithSummary("Authenticate with email and password");

        auth.MapGet("/me", async (
            ClaimsPrincipal user,
            IAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var claim = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            if (!Guid.TryParse(claim, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await service.GetCurrentUserAsync(userId, cancellationToken));
        })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Get the authenticated user's safe profile and roles");

        return endpoints;
    }
}
