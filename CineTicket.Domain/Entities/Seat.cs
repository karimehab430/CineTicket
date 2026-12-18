using CineTicket.Domain.Enums;

namespace CineTicket.Domain.Entities;

public sealed class Seat
{
    private Seat() { }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid CinemaHallId { get; private set; }

    public string Row { get; private set; } = string.Empty;

    public int Number { get; private set; }

    public SeatSection Section { get; private set; }

    public SeatType Type { get; private set; }

    public CinemaHall CinemaHall { get; private set; } = null!;


    internal Seat(CinemaHall cinemaHall, string row, int number, SeatSection section, SeatType type)
    {
        CinemaHall = cinemaHall;
        CinemaHallId = cinemaHall.Id;
        Row = row;
        Number = number;
        Section = section;
        Type = type;
    }
}