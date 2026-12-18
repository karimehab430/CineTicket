using CineTicket.Application.Auth.Interfaces;
using CineTicket.Application.Halls.Interfaces;
using CineTicket.Application.Bookings.Interfaces;
using CineTicket.Application.Movies.Interfaces;
using CineTicket.Application.Screenings.Interfaces;
using CineTicket.Infrastructure.Persistence;
using CineTicket.Infrastructure.Services;
using CineTicket.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CineTicket.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");

        var sqlConnectionString = new SqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(sqlConnectionString.Password))
        {
            var password = configuration["MSSQL_SA_PASSWORD"];
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Set the SQL Server password in User Secrets or the MSSQL_SA_PASSWORD environment variable.");
            }

            sqlConnectionString.Password = password;
        }

        services.AddDbContext<CineTicketDbContext>(options =>
            options.UseSqlServer(sqlConnectionString.ConnectionString));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<CineTicketDbContext>();

        services.AddScoped<IHallManagementService, HallManagementService>();
        services.AddScoped<IMovieCatalogService, MovieCatalogService>();
        services.AddScoped<IScreeningService, ScreeningService>();
        services.AddScoped<ISeatAvailabilityService, SeatAvailabilityService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        return services;
    }
}
