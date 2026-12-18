using CineTicket.Web.Models;

namespace CineTicket.Web.Services.Api;

public sealed class AdminApiClient(ApiRequestClient api)
{
    public Task<IReadOnlyList<HallDto>> GetHallsAsync(CancellationToken cancellationToken = default) =>
        api.GetAsync<IReadOnlyList<HallDto>>("api/admin/halls", cancellationToken);

    public Task<HallDto> GetHallAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<HallDto>($"api/admin/halls/{id:D}", cancellationToken);

    public Task<HallDto> CreateHallAsync(HallWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PostAsync<HallDto>("api/admin/halls", request, cancellationToken);

    public Task<HallDto> UpdateHallAsync(Guid id, HallWriteRequest request, CancellationToken cancellationToken = default) =>
        api.PutAsync<HallDto>($"api/admin/halls/{id:D}", request, cancellationToken);

    public Task<IReadOnlyList<SeatDto>> GetSeatsAsync(Guid hallId, CancellationToken cancellationToken = default) =>
        api.GetAsync<IReadOnlyList<SeatDto>>($"api/admin/halls/{hallId:D}/seats", cancellationToken);

    public Task<IReadOnlyList<SeatDto>> AddSeatsAsync(Guid hallId, SeatLayoutRequest request,
        CancellationToken cancellationToken = default) =>
        api.PostAsync<IReadOnlyList<SeatDto>>($"api/admin/halls/{hallId:D}/seats", request, cancellationToken);

    public Task<IReadOnlyList<SeatDto>> ReplaceSeatsAsync(Guid hallId, SeatLayoutRequest request,
        CancellationToken cancellationToken = default) =>
        api.PutAsync<IReadOnlyList<SeatDto>>($"api/admin/halls/{hallId:D}/seats", request, cancellationToken);
}
