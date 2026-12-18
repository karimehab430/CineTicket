using CineTicket.Application.Common.Exceptions;
using CineTicket.Application.Halls.Dtos;
using CineTicket.Application.Halls.Interfaces;
using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using CineTicket.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CineTicket.Infrastructure.Services;

public sealed class HallManagementService(CineTicketDbContext dbContext) : IHallManagementService
{
    public async Task<IReadOnlyList<HallDto>> GetHallsAsync(CancellationToken cancellationToken = default)
    {
        var halls = await dbContext.CinemaHalls
            .AsNoTracking()
            .Include(hall => hall.Seats)
            .OrderBy(hall => hall.Name)
            .ToListAsync(cancellationToken);
        return halls.Select(ToDto).ToArray();
    }

    public async Task<HallDto> GetHallAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var hall = await LoadHallAsync(id, cancellationToken);
        return ToDto(hall);
    }

    public async Task<HallDto> CreateHallAsync(
        HallWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateName(request);
        var hall = new CinemaHall(request.Name);
        dbContext.CinemaHalls.Add(hall);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(hall);
    }

    public async Task<HallDto> UpdateHallAsync(
        Guid id,
        HallWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateName(request);
        var hall = await dbContext.CinemaHalls
            .Include(item => item.Seats)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Cinema hall", id);
        hall.UpdateName(request.Name);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(hall);
    }

    public async Task<IReadOnlyList<SeatDto>> AddSeatsAsync(
        Guid hallId,
        SeatLayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var definitions = ValidateLayout(request);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Hall(hallId), cancellationToken);
        var hall = await LoadHallAsync(hallId, cancellationToken);
        if (await HasScreeningsAsync(hallId, cancellationToken))
        {
            throw new ResourceConflictException("A hall's seating layout cannot change after screenings have been scheduled.");
        }

        var existingPositions = hall.Seats.Select(seat => (seat.Row, seat.Number)).ToHashSet();
        if (definitions.Any(definition => existingPositions.Contains((definition.Row, definition.Number))))
        {
            throw new ResourceConflictException("One or more requested seat positions already exist in this hall.");
        }

        foreach (var definition in definitions)
        {
            hall.AddSeat(definition.Row, definition.Number, definition.Section, definition.Type);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSeatDtos(hall);
    }

    public async Task<IReadOnlyList<SeatDto>> ReplaceSeatsAsync(
        Guid hallId,
        SeatLayoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var definitions = ValidateLayout(request);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Hall(hallId), cancellationToken);
        var hall = await LoadHallAsync(hallId, cancellationToken);
        var isSameLayout = HasSameLayout(hall, definitions);
        if (isSameLayout)
        {
            await transaction.CommitAsync(cancellationToken);
            return ToSeatDtos(hall);
        }

        if (await HasScreeningsAsync(hallId, cancellationToken))
        {
            throw new ResourceConflictException("A hall's seating layout cannot change after screenings have been scheduled.");
        }

        dbContext.Seats.RemoveRange(hall.Seats);
        await dbContext.SaveChangesAsync(cancellationToken);
        hall.ReplaceSeats(definitions);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSeatDtos(hall);
    }

    public async Task<IReadOnlyList<SeatDto>> GetSeatsAsync(Guid hallId,
        CancellationToken cancellationToken = default)
    {
        var hall = await LoadHallAsync(hallId, cancellationToken);
        return ToSeatDtos(hall);
    }

    private async Task<CinemaHall> LoadHallAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.CinemaHalls
            .Include(hall => hall.Seats)
            .FirstOrDefaultAsync(hall => hall.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Cinema hall", id);

    private Task<bool> HasScreeningsAsync(Guid hallId, CancellationToken cancellationToken) =>
        dbContext.Screenings.AnyAsync(screening => screening.CinemaHallId == hallId, cancellationToken);

    private static void ValidateName(HallWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100)
        {
            throw new RequestValidationException("Hall name is required and must not exceed 100 characters.");
        }
    }

    private static SeatDefinition[] ValidateLayout(SeatLayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Seats is null || request.Seats.Count == 0)
        {
            throw new RequestValidationException("A seating layout must contain at least one seat.");
        }

        var definitions = request.Seats.Select(seat =>
        {
            if (seat is null || string.IsNullOrWhiteSpace(seat.Row) || seat.Row.Trim().Length > 5 ||
                seat.Number <= 0 || !Enum.IsDefined(seat.Section) || !Enum.IsDefined(seat.Type))
            {
                throw new RequestValidationException("Every seat must have a valid row, positive number, section, and type.");
            }

            return new SeatDefinition(seat.Row.Trim().ToUpperInvariant(), seat.Number, seat.Section, seat.Type);
        }).ToArray();

        if (definitions.Select(seat => (seat.Row, seat.Number)).Distinct().Count() != definitions.Length)
        {
            throw new RequestValidationException("Seat positions must be unique within a hall.");
        }

        return definitions;
    }

    private static bool HasSameLayout(CinemaHall hall, IReadOnlyCollection<SeatDefinition> definitions)
    {
        if (hall.Seats.Count != definitions.Count)
        {
            return false;
        }

        var current = hall.Seats.ToDictionary(seat => (seat.Row, seat.Number));
        return definitions.All(definition =>
            current.TryGetValue((definition.Row, definition.Number), out var seat) &&
            seat.Section == definition.Section && seat.Type == definition.Type);
    }

    private static HallDto ToDto(CinemaHall hall) => new(hall.Id, hall.Name, ToSeatDtos(hall));

    private static IReadOnlyList<SeatDto> ToSeatDtos(CinemaHall hall) => hall.Seats
        .OrderBy(seat => seat.Row)
        .ThenBy(seat => seat.Number)
        .Select(seat => new SeatDto(seat.Id, seat.Row, seat.Number, seat.Section, seat.Type))
        .ToArray();
}
