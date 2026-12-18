namespace CineTicket.Web.Models;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount);

public sealed record MovieDto(Guid Id, string Title, string Description, int DurationMinutes, string? PosterUrl);
public sealed record MovieWriteRequest(string Title, string Description, int DurationMinutes, string? PosterUrl);

public enum SeatSection { Stalls = 1, Balcony = 2 }
public enum SeatType { Standard = 1, Premium = 2, Accessible = 3 }
public enum ScreeningStatus { Scheduled = 1, Cancelled = 2 }
public enum BookingStatus { Confirmed = 1, Cancelled = 2 }
public enum TicketStatus { Active = 1, Cancelled = 2 }

public sealed record MovieSummaryDto(Guid Id, string Title, int DurationMinutes);
public sealed record CinemaHallSummaryDto(Guid Id, string Name);
public sealed record ScreeningDto(
    Guid Id,
    DateTimeOffset StartTimeUtc,
    DateTimeOffset EndTimeUtc,
    decimal BasePrice,
    ScreeningStatus Status,
    MovieSummaryDto Movie,
    CinemaHallSummaryDto CinemaHall);
public sealed record ScreeningWriteRequest(Guid MovieId, Guid CinemaHallId, DateTimeOffset StartTimeUtc, decimal BasePrice);
public sealed record ScreeningSeatDto(
    Guid SeatId,
    string Row,
    int Number,
    SeatSection Section,
    SeatType Type,
    bool IsAvailable,
    decimal TicketPrice);

public sealed record SeatWriteRequest(string Row, int Number, SeatSection Section, SeatType Type);
public sealed record HallWriteRequest(string Name);
public sealed record SeatLayoutRequest(IReadOnlyList<SeatWriteRequest> Seats);
public sealed record SeatDto(Guid Id, string Row, int Number, SeatSection Section, SeatType Type);
public sealed record HallDto(Guid Id, string Name, IReadOnlyList<SeatDto> Seats);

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

public sealed record RegisterRequest(string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthenticationResponse(Guid UserId, string Email, string AccessToken, DateTimeOffset ExpiresAtUtc);
public sealed record AuthenticatedUserDto(Guid Id, string Email, IReadOnlyList<string> Roles);

public sealed record ApiProblemDetails(string? Title, string? Detail, int? Status);
