using CineTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CineTicket.Infrastructure.Persistence.Configurations;

public sealed class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.ToTable("Seats");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.CinemaHallId)
            .IsRequired();

        builder.Property(x => x.Row)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(x => x.Number)
            .IsRequired();

        builder.Property(x => x.Section)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.HasIndex(x => new { x.CinemaHallId, x.Row, x.Number })
            .IsUnique();
    }
}
