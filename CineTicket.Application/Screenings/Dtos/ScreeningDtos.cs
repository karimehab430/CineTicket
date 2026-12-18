using CineTicket.Domain.Enums;

namespace CineTicket.Application.Screenings.Dtos;

public sealed record ScreeningWriteRequest(
    Guid MovieId,
    Guid CinemaHallId,
    DateTimeOffset StartTimeUtc,
    decimal BasePrice);

public sealed record ScreeningQuery(
    int PageNumber = 1,
    int PageSize = 20,
    Guid? MovieId = null,
    Guid? CinemaHallId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    ScreeningStatus? Status = null);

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
