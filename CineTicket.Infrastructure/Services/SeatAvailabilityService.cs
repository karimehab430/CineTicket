using CineTicket.Application.Common.Exceptions;
using CineTicket.Application.Screenings.Dtos;
using CineTicket.Application.Screenings.Interfaces;
using CineTicket.Domain.Enums;
using CineTicket.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CineTicket.Infrastructure.Services;

public sealed class SeatAvailabilityService(CineTicketDbContext dbContext) : ISeatAvailabilityService
{
    public async Task<IReadOnlyList<ScreeningSeatDto>> GetSeatsAsync(Guid screeningId,
        CancellationToken cancellationToken = default)
    {
        var screening = await dbContext.Screenings
            .AsNoTracking()
            .Where(item => item.Id == screeningId)
            .Select(item => new { item.CinemaHallId, item.BasePrice })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ResourceNotFoundException("Screening", screeningId);

        return await dbContext.Seats
            .AsNoTracking()
            .Where(seat => seat.CinemaHallId == screening.CinemaHallId)
            .OrderBy(seat => seat.Row)
            .ThenBy(seat => seat.Number)
            .Select(seat => new ScreeningSeatDto(
                seat.Id,
                seat.Row,
                seat.Number,
                seat.Section,
                seat.Type,
                !dbContext.Tickets.Any(ticket => ticket.ScreeningId == screeningId &&
                    ticket.SeatId == seat.Id && ticket.Status == TicketStatus.Active),
                screening.BasePrice))
            .ToListAsync(cancellationToken);
    }
}
