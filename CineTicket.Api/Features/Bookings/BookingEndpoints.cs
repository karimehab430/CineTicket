using System.Security.Claims;
using CineTicket.Application.Bookings.Dtos;
using CineTicket.Application.Bookings.Interfaces;
using CineTicket.Domain.Enums;

namespace CineTicket.Api.Features.Bookings;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var bookings = endpoints.MapGroup("/api/bookings")
            .WithTags("Bookings")
            .RequireAuthorization();

        bookings.MapPost("", async (
            CreateBookingRequest request,
            ClaimsPrincipal user,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(user, out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await service.CreateBookingAsync(userId, request, cancellationToken);
            return Results.Created($"/api/bookings/{result.Id}", result);
        })
            .RequireAuthorization("AuthenticatedCustomer")
            .WithName("CreateBooking")
            .WithSummary("Book one or more seats as the authenticated customer");

        bookings.MapGet("", async (
            int? pageNumber,
            int? pageSize,
            BookingStatus? status,
            Guid? screeningId,
            Guid? movieId,
            Guid? cinemaHallId,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            var query = new BookingQuery(pageNumber ?? 1, pageSize ?? 20, status, screeningId,
                movieId, cinemaHallId, fromUtc, toUtc);
            return Results.Ok(await service.GetBookingsAsync(query, cancellationToken));
        })
            .RequireAuthorization("AdminOnly")
            .WithName("GetAllBookings")
            .WithSummary("List bookings for administrators with filters and pagination");

        bookings.MapGet("/me", async (
            ClaimsPrincipal user,
            int? pageNumber,
            int? pageSize,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(user, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await service.GetMyBookingsAsync(userId, pageNumber ?? 1,
                pageSize ?? 20, cancellationToken));
        })
            .RequireAuthorization("AuthenticatedCustomer")
            .WithName("GetMyBookings")
            .WithSummary("List the authenticated customer's bookings");

        bookings.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(user, out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await service.GetBookingAsync(id, userId,
                user.IsInRole("Admin"), cancellationToken);
            return Results.Ok(result);
        })
            .WithName("GetBooking")
            .WithSummary("Get a booking owned by the customer or available to an administrator");

        bookings.MapPost("/{id:guid}/cancel", async (
            Guid id,
            ClaimsPrincipal user,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(user, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await service.CancelBookingAsync(id, userId, cancellationToken));
        })
            .RequireAuthorization("AuthenticatedCustomer")
            .WithName("CancelBooking")
            .WithSummary("Cancel an owned booking before the screening starts; no refund is processed");

        endpoints.MapGet("/api/tickets/{id:guid}", async (
            Guid id,
            ClaimsPrincipal user,
            IBookingService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(user, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await service.GetTicketAsync(id, userId,
                user.IsInRole("Admin"), cancellationToken));
        })
            .WithTags("Tickets")
            .RequireAuthorization()
            .WithName("GetTicket")
            .WithSummary("Get an owned ticket or retrieve it as an administrator");

        return endpoints;
    }

    private static bool TryGetUserId(ClaimsPrincipal user, out Guid userId)
    {
        var claim = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(claim, out userId);
    }
}
