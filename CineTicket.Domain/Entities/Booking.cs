using CineTicket.Domain.Enums;
using CineTicket.Domain.Exceptions;

namespace CineTicket.Domain.Entities;

public sealed class Booking
{
    private Booking() { }
    private readonly List<Ticket> _tickets = [];

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid UserId { get; private set; }

    public Guid ScreeningId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public decimal TotalAmount { get; private set; }

    public BookingStatus Status { get; private set; }

    public Screening Screening { get; private set; } = null!;

    public IReadOnlyCollection<Ticket> Tickets => _tickets.AsReadOnly();


    public Booking(Guid userId, Screening screening, DateTimeOffset createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(screening);

        UserId = userId;
        Screening = screening;
        ScreeningId = screening.Id;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();

        Status = BookingStatus.Confirmed;
    }

    public void AddTicket(Seat seat, decimal pricePaid)
    {
        ArgumentNullException.ThrowIfNull(seat);

        if (Status != BookingStatus.Confirmed)
        {
            throw new DomainException("Cannot add tickets to a cancelled booking.");
        }

        if (_tickets.Any(ticket => ticket.SeatId == seat.Id))
        {
            throw new DomainException("This seat is already included in the booking.");
        }

        var ticket = new Ticket(this, Screening, seat, pricePaid);

        _tickets.Add(ticket);

        TotalAmount += pricePaid;
    }

    public void Cancel()
    {
        if (Status == BookingStatus.Cancelled)
        {
            return;
        }

        foreach (var ticket in _tickets)
        {
            ticket.Cancel();
        }

        Status = BookingStatus.Cancelled;
    }
}