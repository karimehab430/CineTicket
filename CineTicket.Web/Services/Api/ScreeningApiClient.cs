using CineTicket.Web.Models;

namespace CineTicket.Web.Services.Api;

public sealed class ScreeningApiClient(ApiRequestClient api)
{
    public Task<PagedResult<ScreeningDto>> GetScreeningsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        Guid? movieId = null,
        Guid? cinemaHallId = null,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        ScreeningStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = ApiQueryString.Build(new Dictionary<string, string?>
        {
            ["pageNumber"] = pageNumber.ToString(),
            ["pageSize"] = pageSize.ToString(),
            ["movieId"] = ApiQueryString.Value(movieId),
            ["cinemaHallId"] = ApiQueryString.Value(cinemaHallId),
            ["fromUtc"] = ApiQueryString.Date(fromUtc),
            ["toUtc"] = ApiQueryString.Date(toUtc),
            ["status"] = status?.ToString()
        });
        return api.GetAsync<PagedResult<ScreeningDto>>($"api/screenings{query}", cancellationToken);
    }

    public Task<PagedResult<ScreeningDto>> GetMovieScreeningsAsync(Guid movieId, int pageNumber = 1,
        int pageSize = 50, DateTimeOffset? fromUtc = null, DateTimeOffset? toUtc = null,
        CancellationToken cancellationToken = default)
    {
        var query = ApiQueryString.Build(new Dictionary<string, string?>
        {
            ["pageNumber"] = pageNumber.ToString(),
            ["pageSize"] = pageSize.ToString(),
            ["fromUtc"] = ApiQueryString.Date(fromUtc),
            ["toUtc"] = ApiQueryString.Date(toUtc),
            ["status"] = ScreeningStatus.Scheduled.ToString()
        });
        return api.GetAsync<PagedResult<ScreeningDto>>($"api/movies/{movieId:D}/screenings{query}", cancellationToken);
    }

    public Task<ScreeningDto> GetScreeningAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<ScreeningDto>($"api/screenings/{id:D}", cancellationToken);

    public Task<IReadOnlyList<ScreeningSeatDto>> GetSeatsAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<IReadOnlyList<ScreeningSeatDto>>($"api/screenings/{id:D}/seats", cancellationToken);

    public Task<ScreeningDto> CreateScreeningAsync(ScreeningWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PostAsync<ScreeningDto>("api/admin/screenings", request, cancellationToken);

    public Task<ScreeningDto> UpdateScreeningAsync(Guid id, ScreeningWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PutAsync<ScreeningDto>($"api/admin/screenings/{id:D}", request, cancellationToken);

    public Task<ScreeningDto> CancelScreeningAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.PatchAsync<ScreeningDto>($"api/admin/screenings/{id:D}/cancel", cancellationToken);
}
