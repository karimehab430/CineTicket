using CineTicket.Application.Screenings.Dtos;

namespace CineTicket.Application.Screenings.Interfaces;

public interface ISeatAvailabilityService
{
    Task<IReadOnlyList<ScreeningSeatDto>> GetSeatsAsync(
        Guid screeningId,
        CancellationToken cancellationToken = default);
}
