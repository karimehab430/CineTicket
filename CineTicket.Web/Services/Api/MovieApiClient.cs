using CineTicket.Web.Models;

namespace CineTicket.Web.Services.Api;

public sealed class MovieApiClient(ApiRequestClient api)
{
    public Task<PagedResult<MovieDto>> GetMoviesAsync(int pageNumber = 1, int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<MovieDto>>($"api/movies?pageNumber={pageNumber}&pageSize={pageSize}", cancellationToken);

    public Task<MovieDto> GetMovieAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<MovieDto>($"api/movies/{id:D}", cancellationToken);

    public Task<MovieDto> CreateMovieAsync(MovieWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PostAsync<MovieDto>("api/movies", request, cancellationToken);

    public Task<MovieDto> UpdateMovieAsync(Guid id, MovieWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PutAsync<MovieDto>($"api/movies/{id:D}", request, cancellationToken);

    public Task<MovieDto> ActivateMovieAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.PatchAsync<MovieDto>($"api/movies/{id:D}/activate", cancellationToken);

    public Task<MovieDto> DeactivateMovieAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.PatchAsync<MovieDto>($"api/movies/{id:D}/deactivate", cancellationToken);
}
