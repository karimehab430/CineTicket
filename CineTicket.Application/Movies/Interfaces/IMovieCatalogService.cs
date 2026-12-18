using CineTicket.Application.Common.Pagination;
using CineTicket.Application.Movies.Dtos;

namespace CineTicket.Application.Movies.Interfaces;

public interface IMovieCatalogService
{
    Task<PagedResult<MovieDto>> GetMoviesAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<MovieDto> GetMovieAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MovieDto> CreateMovieAsync(
        MovieWriteRequest request,
        CancellationToken cancellationToken = default);

    Task<MovieDto> UpdateMovieAsync(
        Guid id,
        MovieWriteRequest request,
        CancellationToken cancellationToken = default);

    Task<MovieDto> SetMovieActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);
}
