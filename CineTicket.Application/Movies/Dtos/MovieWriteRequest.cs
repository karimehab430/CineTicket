namespace CineTicket.Application.Movies.Dtos;

public sealed record MovieWriteRequest(
    string Title,
    string Description,
    int DurationMinutes,
    string? PosterUrl);
