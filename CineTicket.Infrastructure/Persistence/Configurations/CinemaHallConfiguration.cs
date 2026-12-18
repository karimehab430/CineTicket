using CineTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CineTicket.Infrastructure.Persistence.Configurations;

public sealed class CinemaHallConfiguration : IEntityTypeConfiguration<CinemaHall>
{
    public void Configure(EntityTypeBuilder<CinemaHall> builder)
    {
        builder.ToTable("CinemaHalls");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasMany(x => x.Seats)
            .WithOne(x => x.CinemaHall)
            .HasForeignKey(x => x.CinemaHallId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Seats)
            .HasField("_seats")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
