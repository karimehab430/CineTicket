using System.ComponentModel.DataAnnotations;

namespace CineTicket.Web.Models;

public sealed class MovieFormModel
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int DurationMinutes { get; set; } = 90;

    [Url, StringLength(2048)]
    public string? PosterUrl { get; set; }
}

public sealed class HallFormModel
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}

public sealed class SeatLayoutFormModel
{
    [Required]
    public string Rows { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int StartNumber { get; set; } = 1;

    [Range(1, int.MaxValue)]
    public int EndNumber { get; set; } = 10;

    public SeatSection Section { get; set; } = SeatSection.Stalls;

    public SeatType Type { get; set; } = SeatType.Standard;
}

public sealed class ScreeningFormModel
{
    [Required]
    public Guid MovieId { get; set; }

    [Required]
    public Guid CinemaHallId { get; set; }

    [Required]
    public DateTime StartTimeLocal { get; set; } = DateTime.UtcNow.Date.AddDays(1).AddHours(18);

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal BasePrice { get; set; } = 15m;
}
