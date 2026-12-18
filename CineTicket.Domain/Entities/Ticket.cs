using CineTicket.Domain.Enums;
using CineTicket.Domain.Exceptions;

namespace CineTicket.Domain.Entities;

public sealed class Ticket
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid BookingId { get; private set; }

    public Guid ScreeningId { get; private set; }

    public Guid SeatId { get; private set; }

    public decimal PricePaid { get; private set; }

    public TicketStatus Status { get; private set; }

    public Booking Booking { get; private set; } = null!;

    public Screening Screening { get; private set; } = null!;

    public Seat Seat { get; private set; } = null!;

    private Ticket() { }

    internal Ticket(
        Booking booking,
        Screening screening,
        Seat seat,
        decimal pricePaid)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pricePaid);

        if (booking.ScreeningId != screening.Id)
        {
            throw new DomainException("Ticket screening must match booking screening.");
        }

        if (screening.CinemaHallId != seat.CinemaHallId)
        {
            throw new DomainException("Seat does not belong to the screening's cinema hall.");
        }

        Booking = booking;
        BookingId = booking.Id;
        Screening = screening;
        ScreeningId = screening.Id;
        Seat = seat;
        SeatId = seat.Id;
        PricePaid = pricePaid;
        Status = TicketStatus.Active;
    }

    internal void Cancel()
    {
        Status = TicketStatus.Cancelled;
    }
}