using CineTicket.Domain.Enums;
using CineTicket.Domain.Exceptions;

namespace CineTicket.Domain.Entities;

public sealed class CinemaHall
{
    private CinemaHall() { }

    private readonly List<Seat> _seats = [];

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; } = string.Empty;

    public IReadOnlyCollection<Seat> Seats => _seats.AsReadOnly();

    public CinemaHall(string name)
    {
        UpdateName(name);
    }

    public void UpdateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Trim().Length > 100)
        {
            throw new ArgumentException("Hall name cannot exceed 100 characters.", nameof(name));
        }

        Name = name.Trim();
    }

    public Seat AddSeat(string row, int number, SeatSection section, SeatType type)
    {
        var normalizedRow = NormalizeRow(row);
        ValidateSeat(number, section, type);
        if (_seats.Any(seat => seat.Row == normalizedRow && seat.Number == number))
        {
            throw new DomainException($"Seat {normalizedRow}{number} already exists.");
        }

        var seat = new Seat(this, normalizedRow, number, section, type);
        _seats.Add(seat);
        return seat;
    }

    public void ReplaceSeats(IReadOnlyCollection<SeatDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        if (definitions.Count == 0)
        {
            throw new ArgumentException("A seating layout must contain at least one seat.", nameof(definitions));
        }

        var normalizedDefinitions = definitions
            .Select(definition => definition with { Row = NormalizeRow(definition.Row) })
            .ToArray();

        if (normalizedDefinitions.Any(definition => definition.Number <= 0 ||
            !Enum.IsDefined(definition.Section) || !Enum.IsDefined(definition.Type)))
        {
            throw new ArgumentException("Seat number, section, or type is invalid.", nameof(definitions));
        }

        if (normalizedDefinitions.Select(definition => (definition.Row, definition.Number)).Distinct().Count()
            != normalizedDefinitions.Length)
        {
            throw new DomainException("Seat positions must be unique within a hall.");
        }

        _seats.Clear();
        foreach (var definition in normalizedDefinitions)
        {
            _seats.Add(new Seat(this, definition.Row, definition.Number, definition.Section, definition.Type));
        }
    }

    private static string NormalizeRow(string row)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(row);
        var normalizedRow = row.Trim().ToUpperInvariant();
        if (normalizedRow.Length > 5)
        {
            throw new ArgumentException("Seat row cannot exceed 5 characters.", nameof(row));
        }

        return normalizedRow;
    }

    private static void ValidateSeat(int number, SeatSection section, SeatType type)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        if (!Enum.IsDefined(section) || !Enum.IsDefined(type))
        {
            throw new ArgumentException("Seat section or type is invalid.");
        }
    }
}
