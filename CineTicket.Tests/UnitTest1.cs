using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using CineTicket.Domain.Exceptions;

namespace CineTicket.Tests;

public sealed class DomainTests
{
    [Fact]
    public void MovieRejectsInvalidDataAndNormalizesText()
    {
        Assert.Throws<ArgumentException>(() => new Movie(" ", "Description", 90, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Movie("Title", "Description", 0, null));

        var movie = new Movie("  Film  ", "  A description  ", 90, null);

        Assert.Equal("Film", movie.Title);
        Assert.Equal("A description", movie.Description);
    }

    [Fact]
    public void HallNormalizesRowsAndRejectsDuplicatePositions()
    {
        var hall = new CinemaHall("Main Hall");
        var seat = hall.AddSeat(" a ", 1, SeatSection.Stalls, SeatType.Standard);

        Assert.Equal("A", seat.Row);
        Assert.Throws<DomainException>(() => hall.AddSeat("A", 1, SeatSection.Balcony, SeatType.Premium));
    }

    [Fact]
    public void ScreeningValidatesPriceAndTimeAndStoresUtc()
    {
        var movie = new Movie("Film", "Description", 90, null);
        var hall = new CinemaHall("Main Hall");
        var start = DateTimeOffset.UtcNow.AddHours(2).ToOffset(TimeSpan.FromHours(5));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Screening(movie, hall, start, start.AddMinutes(90), 0));
        Assert.Throws<ArgumentException>(() =>
            new Screening(movie, hall, start, start, 20));

        var screening = new Screening(movie, hall, start, start.AddMinutes(90), 20);

        Assert.Equal(TimeSpan.Zero, screening.StartTimeUtc.Offset);
        Assert.Equal(TimeSpan.Zero, screening.EndTimeUtc.Offset);
        Assert.Equal(movie.Id, screening.MovieId);
        Assert.Equal(hall.Id, screening.CinemaHallId);
    }

    [Fact]
    public void BookingCreatesPricedTicketsAndCancellationReleasesThem()
    {
        var movie = new Movie("Film", "Description", 90, null);
        var hall = new CinemaHall("Main Hall");
        var seat = hall.AddSeat("A", 1, SeatSection.Stalls, SeatType.Standard);
        var start = DateTimeOffset.UtcNow.AddHours(2);
        var screening = new Screening(movie, hall, start, start.AddMinutes(90), 25m);
        var booking = new Booking(Guid.NewGuid(), screening, DateTimeOffset.UtcNow);

        booking.AddTicket(seat, screening.BasePrice);

        var ticket = Assert.Single(booking.Tickets);
        Assert.Equal(screening.Id, booking.ScreeningId);
        Assert.Equal(screening.Id, ticket.ScreeningId);
        Assert.Equal(seat.Id, ticket.SeatId);
        Assert.Equal(booking.Id, ticket.BookingId);
        Assert.Equal(25m, booking.TotalAmount);
        Assert.Equal(TicketStatus.Active, ticket.Status);

        booking.Cancel();

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(TicketStatus.Cancelled, ticket.Status);
    }
}
