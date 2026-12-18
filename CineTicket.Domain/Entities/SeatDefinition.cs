using CineTicket.Domain.Enums;

namespace CineTicket.Domain.Entities;

public sealed record SeatDefinition(
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type);
