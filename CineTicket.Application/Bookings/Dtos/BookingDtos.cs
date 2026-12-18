using CineTicket.Domain.Enums;

namespace CineTicket.Application.Bookings.Dtos;

public sealed record CreateBookingRequest(Guid ScreeningId, IReadOnlyList<Guid> SeatIds);

public sealed record BookingQuery(
    int PageNumber = 1,
    int PageSize = 20,
    BookingStatus? Status = null,
    Guid? ScreeningId = null,
    Guid? MovieId = null,
    Guid? CinemaHallId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null);

public sealed record BookingTicketDto(
    Guid TicketId,
    Guid SeatId,
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type,
    decimal PricePaid,
    TicketStatus Status);

public sealed record BookingDto(
    Guid Id,
    Guid UserId,
    Guid ScreeningId,
    DateTimeOffset CreatedAtUtc,
    decimal TotalAmount,
    BookingStatus Status,
    string MovieTitle,
    string CinemaHallName,
    IReadOnlyList<BookingTicketDto> Tickets);

public sealed record TicketDto(
    Guid Id,
    Guid BookingId,
    Guid ScreeningId,
    Guid SeatId,
    string Row,
    int Number,
    string MovieTitle,
    DateTimeOffset ScreeningStartTimeUtc,
    decimal PricePaid,
    TicketStatus Status);
