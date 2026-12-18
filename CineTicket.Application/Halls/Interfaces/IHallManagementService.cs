using CineTicket.Application.Halls.Dtos;

namespace CineTicket.Application.Halls.Interfaces;

public interface IHallManagementService
{
    Task<IReadOnlyList<HallDto>> GetHallsAsync(CancellationToken cancellationToken = default);

    Task<HallDto> GetHallAsync(Guid id, CancellationToken cancellationToken = default);

    Task<HallDto> CreateHallAsync(HallWriteRequest request, CancellationToken cancellationToken = default);

    Task<HallDto> UpdateHallAsync(Guid id, HallWriteRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeatDto>> AddSeatsAsync(
        Guid hallId,
        SeatLayoutRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeatDto>> ReplaceSeatsAsync(
        Guid hallId,
        SeatLayoutRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeatDto>> GetSeatsAsync(Guid hallId, CancellationToken cancellationToken = default);
}
