using CineTicket.Domain.Enums;

namespace CineTicket.Application.Halls.Dtos;

public sealed record HallWriteRequest(string Name);

public sealed record SeatWriteRequest(
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type);

public sealed record SeatLayoutRequest(IReadOnlyList<SeatWriteRequest> Seats);

public sealed record SeatDto(
    Guid Id,
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type);

public sealed record HallDto(
    Guid Id,
    string Name,
    IReadOnlyList<SeatDto> Seats);
