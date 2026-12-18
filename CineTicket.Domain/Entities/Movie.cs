using System;
using System.Collections.Generic;
using System.Text;

namespace CineTicket.Domain.Entities
{
    public sealed class Movie
    {
        private Movie() { }

        public Guid Id { get; private set; } = Guid.NewGuid();

        public string Title { get; private set; } = string.Empty;

        public string Description { get; private set; } = string.Empty;

        public int DurationMinutes { get; private set; }

        public string? PosterUrl { get; private set; }

        public bool IsActive { get; private set; }

        public Movie(string title, string description, int durationMinutes, string? posterUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

            Title = title.Trim();
            Description = description.Trim();
            DurationMinutes = durationMinutes;
            PosterUrl = posterUrl;
            IsActive = true;
        }
        public void UpdateDetails(string title, string description, int durationMinutes, string? posterUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

            Title = title.Trim();
            Description = description.Trim();
            DurationMinutes = durationMinutes;
            PosterUrl = posterUrl;
        }

        public void Activate() => IsActive = true;
        public void Deactivate() => IsActive = false;
    }
}
