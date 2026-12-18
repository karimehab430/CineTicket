using CineTicket.Application.Halls.Dtos;
using CineTicket.Application.Halls.Interfaces;

namespace CineTicket.Api.Features.Halls;

public static class HallEndpoints
{
    public static IEndpointRouteBuilder MapHallEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var halls = endpoints.MapGroup("/api/admin/halls")
            .WithTags("Cinema Halls")
            .RequireAuthorization("AdminOnly");

        halls.MapGet("", async (
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetHallsAsync(cancellationToken)))
            .WithName("GetHalls")
            .WithSummary("List cinema halls and their seating layouts");

        halls.MapGet("/{id:guid}", async (
            Guid id,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetHallAsync(id, cancellationToken)))
            .WithName("GetHall")
            .WithSummary("Get a cinema hall and its seats");

        halls.MapPost("", async (
            HallWriteRequest request,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateHallAsync(request, cancellationToken);
            return Results.Created($"/api/admin/halls/{result.Id}", result);
        })
            .WithName("CreateHall")
            .WithSummary("Create a cinema hall");

        halls.MapPut("/{id:guid}", async (
            Guid id,
            HallWriteRequest request,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.UpdateHallAsync(id, request, cancellationToken)))
            .WithName("UpdateHall")
            .WithSummary("Update a cinema hall");

        halls.MapPost("/{id:guid}/seats", async (
            Guid id,
            SeatLayoutRequest request,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.AddSeatsAsync(id, request, cancellationToken)))
            .WithName("AddHallSeats")
            .WithSummary("Add seats to a cinema hall");

        halls.MapPut("/{id:guid}/seats", async (
            Guid id,
            SeatLayoutRequest request,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.ReplaceSeatsAsync(id, request, cancellationToken)))
            .WithName("ReplaceHallSeats")
            .WithSummary("Replace a cinema hall seating layout");

        halls.MapGet("/{id:guid}/seats", async (
            Guid id,
            IHallManagementService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetSeatsAsync(id, cancellationToken)))
            .WithName("GetHallSeats")
            .WithSummary("Get the seats in a cinema hall");

        return endpoints;
    }
}
