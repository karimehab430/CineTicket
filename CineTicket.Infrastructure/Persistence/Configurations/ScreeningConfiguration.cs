using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CineTicket.Infrastructure.Persistence.Configurations;

public sealed class ScreeningConfiguration : IEntityTypeConfiguration<Screening>
{
    public void Configure(EntityTypeBuilder<Screening> builder)
    {
        builder.ToTable("Screenings");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.MovieId).IsRequired();
        builder.Property(x => x.CinemaHallId).IsRequired();

        builder.Property(x => x.StartTimeUtc)
            .IsRequired();

        builder.Property(x => x.EndTimeUtc)
            .IsRequired();

        builder.Property(x => x.BasePrice)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasOne(x => x.Movie)
            .WithMany()
            .HasForeignKey(x => x.MovieId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CinemaHall)
            .WithMany()
            .HasForeignKey(x => x.CinemaHallId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.StartTimeUtc);
        builder.HasIndex(x => new { x.CinemaHallId, x.StartTimeUtc });
        builder.HasIndex(x => new { x.Status, x.StartTimeUtc });
    }
}
