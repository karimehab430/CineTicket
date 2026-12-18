using CineTicket.Domain.Enums;

namespace CineTicket.Application.Screenings.Dtos;

public sealed record ScreeningSeatDto(
    Guid SeatId,
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type,
    bool IsAvailable,
    decimal TicketPrice);
