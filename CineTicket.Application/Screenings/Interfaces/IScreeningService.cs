using CineTicket.Application.Common.Pagination;
using CineTicket.Application.Screenings.Dtos;

namespace CineTicket.Application.Screenings.Interfaces;

public interface IScreeningService
{
    Task<PagedResult<ScreeningDto>> GetScreeningsAsync(
        ScreeningQuery query,
        CancellationToken cancellationToken = default);

    Task<ScreeningDto> GetScreeningAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<ScreeningDto>> GetMovieScreeningsAsync(
        Guid movieId,
        ScreeningQuery query,
        CancellationToken cancellationToken = default);

    Task<ScreeningDto> CreateScreeningAsync(
        ScreeningWriteRequest request,
        CancellationToken cancellationToken = default);

    Task<ScreeningDto> UpdateScreeningAsync(
        Guid id,
        ScreeningWriteRequest request,
        CancellationToken cancellationToken = default);

    Task<ScreeningDto> CancelScreeningAsync(Guid id, CancellationToken cancellationToken = default);
}
