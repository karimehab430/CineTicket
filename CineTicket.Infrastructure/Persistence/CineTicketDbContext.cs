using CineTicket.Domain.Entities;
using CineTicket.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CineTicket.Infrastructure.Persistence
{
    public sealed class CineTicketDbContext(DbContextOptions<CineTicketDbContext> options)
        : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
    {
        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<CinemaHall> CinemaHalls => Set<CinemaHall>();
        public DbSet<Seat> Seats => Set<Seat>();
        public DbSet<Screening> Screenings => Set<Screening>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Ticket> Tickets => Set<Ticket>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CineTicketDbContext).Assembly);
        }
    }
}
