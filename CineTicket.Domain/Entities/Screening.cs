using CineTicket.Domain.Enums;
using CineTicket.Domain.Exceptions;

namespace CineTicket.Domain.Entities;

public sealed class Screening
{
    private Screening() { }
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid MovieId { get; private set; }

    public Guid CinemaHallId { get; private set; }

    public DateTimeOffset StartTimeUtc { get; private set; }

    public DateTimeOffset EndTimeUtc { get; private set; }

    public decimal BasePrice { get; private set; }

    public ScreeningStatus Status { get; private set; }

    public Movie Movie { get; private set; } = null!;

    public CinemaHall CinemaHall { get; private set; } = null!;


    public Screening(Movie movie, CinemaHall cinemaHall, DateTimeOffset startTimeUtc, DateTimeOffset endTimeUtc,
        decimal basePrice)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(cinemaHall);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(basePrice);

        startTimeUtc = startTimeUtc.ToUniversalTime();
        endTimeUtc = endTimeUtc.ToUniversalTime();

        if (endTimeUtc <= startTimeUtc)
        {
            throw new ArgumentException("Screening end time must be after start time.");
        }

        Movie = movie;
        MovieId = movie.Id;
        CinemaHall = cinemaHall;
        CinemaHallId = cinemaHall.Id;

        StartTimeUtc = startTimeUtc;
        EndTimeUtc = endTimeUtc;
        BasePrice = basePrice;
        Status = ScreeningStatus.Scheduled;
    }

    public void Update(Movie movie, CinemaHall cinemaHall, DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc, decimal basePrice)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(cinemaHall);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(basePrice);
        if (Status != ScreeningStatus.Scheduled)
        {
            throw new DomainException("A cancelled screening cannot be updated.");
        }

        UpdateSchedule(startTimeUtc, endTimeUtc);
        Movie = movie;
        MovieId = movie.Id;
        CinemaHall = cinemaHall;
        CinemaHallId = cinemaHall.Id;
        BasePrice = basePrice;
    }

    public void UpdateSchedule(DateTimeOffset startTimeUtc, DateTimeOffset endTimeUtc)
    {
        startTimeUtc = startTimeUtc.ToUniversalTime();
        endTimeUtc = endTimeUtc.ToUniversalTime();

        if (endTimeUtc <= startTimeUtc)
        {
            throw new ArgumentException("Screening end time must be after start time.");
        }

        StartTimeUtc = startTimeUtc;
        EndTimeUtc = endTimeUtc;
    }

    public void UpdateBasePrice(decimal basePrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(basePrice);

        BasePrice = basePrice;
    }

    public void Cancel()
    {
        if (Status == ScreeningStatus.Cancelled)
        {
            throw new DomainException("The screening is already cancelled.");
        }

        Status = ScreeningStatus.Cancelled;
    }
}