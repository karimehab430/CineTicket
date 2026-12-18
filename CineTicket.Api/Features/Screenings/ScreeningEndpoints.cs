using CineTicket.Application.Screenings.Dtos;
using CineTicket.Application.Screenings.Interfaces;
using CineTicket.Domain.Enums;

namespace CineTicket.Api.Features.Screenings;

public static class ScreeningEndpoints
{
    public static IEndpointRouteBuilder MapScreeningEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var screenings = endpoints.MapGroup("/api/screenings")
            .WithTags("Screenings");

        screenings.MapGet("", async (
            int? pageNumber,
            int? pageSize,
            Guid? movieId,
            Guid? cinemaHallId,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            ScreeningStatus? status,
            IScreeningService service,
            CancellationToken cancellationToken) =>
        {
            var query = new ScreeningQuery(pageNumber ?? 1, pageSize ?? 20, movieId, cinemaHallId,
                fromUtc, toUtc, status);
            return Results.Ok(await service.GetScreeningsAsync(query, cancellationToken));
        })
            .WithName("GetScreenings")
            .WithSummary("Get paginated screenings with optional movie, hall, date, and status filters");

        screenings.MapGet("/{id:guid}", async (
            Guid id,
            IScreeningService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetScreeningAsync(id, cancellationToken)))
            .WithName("GetScreening")
            .WithSummary("Get screening details");

        screenings.MapGet("/{id:guid}/seats", async (
            Guid id,
            ISeatAvailabilityService seatService,
            CancellationToken cancellationToken) =>
            Results.Ok(await seatService.GetSeatsAsync(id, cancellationToken)))
            .WithName("GetScreeningSeats")
            .WithSummary("Get seat availability for a screening");

        endpoints.MapGet("/api/movies/{movieId:guid}/screenings", async (
            Guid movieId,
            int? pageNumber,
            int? pageSize,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            ScreeningStatus? status,
            IScreeningService service,
            CancellationToken cancellationToken) =>
        {
            var query = new ScreeningQuery(pageNumber ?? 1, pageSize ?? 20, FromUtc: fromUtc,
                ToUtc: toUtc, Status: status);
            return Results.Ok(await service.GetMovieScreeningsAsync(movieId, query, cancellationToken));
        })
            .WithTags("Screenings")
            .WithName("GetMovieScreenings")
            .WithSummary("Get screenings for an active movie");

        var management = endpoints.MapGroup("/api/admin/screenings")
            .WithTags("Screenings")
            .RequireAuthorization("CanManageSchedules");

        management.MapPost("", async (
            ScreeningWriteRequest request,
            IScreeningService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateScreeningAsync(request, cancellationToken);
            return Results.Created($"/api/screenings/{result.Id}", result);
        })
            .WithName("CreateScreening")
            .WithSummary("Schedule a movie screening");

        management.MapPut("/{id:guid}", async (
            Guid id,
            ScreeningWriteRequest request,
            IScreeningService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.UpdateScreeningAsync(id, request, cancellationToken)))
            .WithName("UpdateScreening")
            .WithSummary("Update a screening schedule and ticket price");

        management.MapPatch("/{id:guid}/cancel", async (
            Guid id,
            IScreeningService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.CancelScreeningAsync(id, cancellationToken)))
            .WithName("CancelScreening")
            .WithSummary("Cancel a screening without active tickets");

        return endpoints;
    }
}
