namespace CineTicket.Application.Movies.Dtos;

public sealed record MovieDto(
    Guid Id,
    string Title,
    string Description,
    int DurationMinutes,
    string? PosterUrl);
