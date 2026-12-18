using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CineTicket.Application.Auth.Dtos;
using CineTicket.Application.Bookings.Dtos;
using CineTicket.Application.Common.Pagination;
using CineTicket.Application.Movies.Dtos;
using CineTicket.Application.Screenings.Dtos;
using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using CineTicket.Infrastructure.Identity;
using CineTicket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CineTicket.Tests.Integration;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SqlServerApiCollection : ICollectionFixture<SqlServerApiFactory>
{
    public const string Name = "SQL Server API";
}

[Collection(SqlServerApiCollection.Name)]
public sealed class BookingIntegrationTests(SqlServerApiFactory factory)
{
    [SqlServerFact]
    public async Task ConcurrentBookingsForSameSeatHaveOneSuccessAndNoPartialBooking()
    {
        using var firstClient = factory.CreateClient();
        using var secondClient = factory.CreateClient();
        var screening = await SeedScreeningAsync(factory, 25m);
        var firstUser = await RegisterAsync(firstClient);
        var secondUser = await RegisterAsync(secondClient);

        var firstRequest = CreateBookingMessage(firstUser.AccessToken, screening.ScreeningId, screening.SeatId);
        var secondRequest = CreateBookingMessage(secondUser.AccessToken, screening.ScreeningId, screening.SeatId);
        var responses = await Task.WhenAll(firstClient.SendAsync(firstRequest), secondClient.SendAsync(secondRequest));

        Assert.Single(responses.Where(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Single(responses.Where(response => response.StatusCode == HttpStatusCode.Conflict));

        await using var dbContext = factory.CreateDbContextForTests();
        Assert.Equal(1, await dbContext.Tickets.CountAsync(ticket =>
            ticket.ScreeningId == screening.ScreeningId && ticket.SeatId == screening.SeatId));
        Assert.Equal(1, await dbContext.Tickets.CountAsync(ticket =>
            ticket.ScreeningId == screening.ScreeningId && ticket.SeatId == screening.SeatId &&
            ticket.Status == TicketStatus.Active));
        Assert.Equal(1, await dbContext.Bookings.CountAsync(booking => booking.ScreeningId == screening.ScreeningId));
    }

    [SqlServerFact]
    public async Task CancellationReleasesSeatsAndBookingOwnershipIsEnforced()
    {
        using var firstClient = factory.CreateClient();
        using var secondClient = factory.CreateClient();
        var screening = await SeedScreeningAsync(factory, 32m);
        var firstUser = await RegisterAsync(firstClient);
        var secondUser = await RegisterAsync(secondClient);

        using var bookingResponse = await firstClient.SendAsync(CreateBookingMessage(
            firstUser.AccessToken, screening.ScreeningId, screening.SeatId));
        Assert.Equal(HttpStatusCode.Created, bookingResponse.StatusCode);
        var booking = await bookingResponse.Content.ReadFromJsonAsync<BookingDto>();
        Assert.NotNull(booking);
        Assert.Equal(32m, booking.TotalAmount);

        using var forbiddenRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/bookings/{booking.Id}");
        forbiddenRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secondUser.AccessToken);
        using var forbiddenResponse = await secondClient.SendAsync(forbiddenRequest);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);

        using var cancellationRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/bookings/{booking.Id}/cancel");
        cancellationRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", firstUser.AccessToken);
        using var cancellationResponse = await firstClient.SendAsync(cancellationRequest);
        Assert.Equal(HttpStatusCode.OK, cancellationResponse.StatusCode);

        using var availabilityResponse = await firstClient.GetAsync($"/api/screenings/{screening.ScreeningId}/seats");
        var availability = await availabilityResponse.Content.ReadFromJsonAsync<ScreeningSeatDto[]>();
        Assert.NotNull(availability);
        Assert.True(Assert.Single(availability).IsAvailable);

        using var replacementResponse = await secondClient.SendAsync(CreateBookingMessage(
            secondUser.AccessToken, screening.ScreeningId, screening.SeatId));
        Assert.Equal(HttpStatusCode.Created, replacementResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task DeactivatedMovieScreeningsAreHiddenAndCannotBeBooked()
    {
        using var client = factory.CreateClient();
        var screening = await SeedScreeningAsync(factory, 20m);
        var user = await RegisterAsync(client);

        await using (var dbContext = factory.CreateDbContextForTests())
        {
            var movie = await dbContext.Movies.SingleAsync(item => item.Id == screening.MovieId);
            movie.Deactivate();
            await dbContext.SaveChangesAsync();
        }

        using var screeningListResponse = await client.GetAsync($"/api/screenings?movieId={screening.MovieId}");
        Assert.Equal(HttpStatusCode.OK, screeningListResponse.StatusCode);
        var screeningPage = await screeningListResponse.Content.ReadFromJsonAsync<PagedResult<ScreeningDto>>();
        Assert.NotNull(screeningPage);
        Assert.Empty(screeningPage.Items);

        using var movieScreeningsResponse = await client.GetAsync($"/api/movies/{screening.MovieId}/screenings");
        Assert.Equal(HttpStatusCode.NotFound, movieScreeningsResponse.StatusCode);

        using var bookingResponse = await client.SendAsync(CreateBookingMessage(
            user.AccessToken, screening.ScreeningId, screening.SeatId));
        Assert.Equal(HttpStatusCode.Conflict, bookingResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task UnauthenticatedBookingAndDuplicateRegistrationAreRejected()
    {
        using var client = factory.CreateClient();
        var screening = await SeedScreeningAsync(factory, 20m);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(new CreateBookingRequest(screening.ScreeningId, [screening.SeatId]))
        };
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var user = await RegisterAsync(client);
        using var duplicate = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(user.Email, "Secure-Test1!"));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [SqlServerFact]
    public async Task TheaterManagerCanManageScreeningsButNotMoviesOrHalls()
    {
        using var client = factory.CreateClient();
        var screening = await SeedScreeningAsync(factory, 20m);
        var user = await RegisterAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var account = await userManager.FindByIdAsync(user.UserId.ToString());
            Assert.NotNull(account);
            var result = await userManager.AddToRoleAsync(account, "TheaterManager");
            Assert.True(result.Succeeded);
        }

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(user.Email, "Secure-Test1!"));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var manager = await loginResponse.Content.ReadFromJsonAsync<AuthenticationResponse>();
        Assert.NotNull(manager);

        using var moviesRequest = new HttpRequestMessage(HttpMethod.Post, "/api/movies")
        {
            Content = JsonContent.Create(new { title = "New", description = "Description", durationMinutes = 90 })
        };
        moviesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        using var moviesResponse = await client.SendAsync(moviesRequest);
        Assert.Equal(HttpStatusCode.Forbidden, moviesResponse.StatusCode);

        using var hallsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/admin/halls");
        hallsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        using var hallsResponse = await client.SendAsync(hallsRequest);
        Assert.Equal(HttpStatusCode.Forbidden, hallsResponse.StatusCode);

        var scheduledStart = DateTimeOffset.UtcNow.AddDays(1);
        using var schedulesRequest = new HttpRequestMessage(HttpMethod.Post, "/api/admin/screenings")
        {
            Content = JsonContent.Create(new
            {
                screening.MovieId,
                screening.CinemaHallId,
                startTimeUtc = scheduledStart,
                basePrice = 20m
            })
        };
        schedulesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        using var schedulesResponse = await client.SendAsync(schedulesRequest);
        Assert.Equal(HttpStatusCode.Created, schedulesResponse.StatusCode);

        using var duplicateScheduleRequest = new HttpRequestMessage(HttpMethod.Post, "/api/admin/screenings")
        {
            Content = JsonContent.Create(new
            {
                screening.MovieId,
                screening.CinemaHallId,
                startTimeUtc = scheduledStart,
                basePrice = 20m
            })
        };
        duplicateScheduleRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", manager.AccessToken);
        using var duplicateScheduleResponse = await client.SendAsync(duplicateScheduleRequest);
        Assert.Equal(HttpStatusCode.Conflict, duplicateScheduleResponse.StatusCode);
    }

    [SqlServerFact]
    public async Task AdminCanManageMoviesAndHallSeatsAndInactiveMoviesAreHidden()
    {
        using var client = factory.CreateClient();
        var user = await RegisterAsync(client);
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var account = await userManager.FindByIdAsync(user.UserId.ToString());
            Assert.NotNull(account);
            Assert.True((await userManager.AddToRoleAsync(account, "Admin")).Succeeded);
        }

        using var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(user.Email, "Secure-Test1!"));
        var admin = await loginResponse.Content.ReadFromJsonAsync<AuthenticationResponse>();
        Assert.NotNull(admin);

        using var createMovieRequest = new HttpRequestMessage(HttpMethod.Post, "/api/movies")
        {
            Content = JsonContent.Create(new MovieWriteRequest("Test Film", "Test description", 95, "https://example.test/poster.jpg"))
        };
        createMovieRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var createMovieResponse = await client.SendAsync(createMovieRequest);
        Assert.Equal(HttpStatusCode.Created, createMovieResponse.StatusCode);
        var movie = await createMovieResponse.Content.ReadFromJsonAsync<MovieDto>();
        Assert.NotNull(movie);

        using var invalidMovieRequest = new HttpRequestMessage(HttpMethod.Post, "/api/movies")
        {
            Content = JsonContent.Create(new MovieWriteRequest(" ", " ", 0, "not-a-url"))
        };
        invalidMovieRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var invalidMovieResponse = await client.SendAsync(invalidMovieRequest);
        Assert.Equal(HttpStatusCode.BadRequest, invalidMovieResponse.StatusCode);

        using var deactivateRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/movies/{movie.Id}/deactivate");
        deactivateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var deactivateResponse = await client.SendAsync(deactivateRequest);
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        using var inactiveMovieResponse = await client.GetAsync($"/api/movies/{movie.Id}");
        Assert.Equal(HttpStatusCode.NotFound, inactiveMovieResponse.StatusCode);
        using var movieListResponse = await client.GetAsync("/api/movies");
        var moviePage = await movieListResponse.Content.ReadFromJsonAsync<PagedResult<MovieDto>>();
        Assert.NotNull(moviePage);
        Assert.DoesNotContain(moviePage.Items, item => item.Id == movie.Id);

        using var createHallRequest = new HttpRequestMessage(HttpMethod.Post, "/api/admin/halls")
        {
            Content = JsonContent.Create(new { name = "Integration Hall" })
        };
        createHallRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var createHallResponse = await client.SendAsync(createHallRequest);
        Assert.Equal(HttpStatusCode.Created, createHallResponse.StatusCode);
        var hall = await createHallResponse.Content.ReadFromJsonAsync<CineTicket.Application.Halls.Dtos.HallDto>();
        Assert.NotNull(hall);

        using var addSeatsRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/admin/halls/{hall.Id}/seats")
        {
            Content = JsonContent.Create(new
            {
                seats = new[]
                {
                    new { row = " a ", number = 1, section = SeatSection.Stalls, type = SeatType.Standard },
                    new { row = "A", number = 2, section = SeatSection.Balcony, type = SeatType.Premium }
                }
            })
        };
        addSeatsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var addSeatsResponse = await client.SendAsync(addSeatsRequest);
        Assert.Equal(HttpStatusCode.OK, addSeatsResponse.StatusCode);
        var seats = await addSeatsResponse.Content.ReadFromJsonAsync<CineTicket.Application.Halls.Dtos.SeatDto[]>();
        Assert.NotNull(seats);
        Assert.Equal(2, seats.Length);
        Assert.All(seats, seat => Assert.NotEqual(Guid.Empty, seat.Id));

        using var duplicateSeatRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/admin/halls/{hall.Id}/seats")
        {
            Content = JsonContent.Create(new
            {
                seats = new[]
                {
                    new { row = "B", number = 1, section = SeatSection.Stalls, type = SeatType.Standard },
                    new { row = " b ", number = 1, section = SeatSection.Stalls, type = SeatType.Standard }
                }
            })
        };
        duplicateSeatRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin.AccessToken);
        using var duplicateSeatResponse = await client.SendAsync(duplicateSeatRequest);
        Assert.Equal(HttpStatusCode.BadRequest, duplicateSeatResponse.StatusCode);
    }

    private static HttpRequestMessage CreateBookingMessage(string token, Guid screeningId, Guid seatId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(new CreateBookingRequest(screeningId, [seatId]))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static async Task<AuthenticationResponse> RegisterAsync(HttpClient client)
    {
        var email = $"customer-{Guid.NewGuid():N}@example.test";
        using var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email, "Secure-Test1!"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthenticationResponse>())!;
    }

    private static async Task<SeededScreening> SeedScreeningAsync(SqlServerApiFactory factory, decimal price)
    {
        await using var dbContext = factory.CreateDbContextForTests();
        var movie = new Movie($"Film-{Guid.NewGuid():N}", "Integration test film", 90, null);
        var hall = new CinemaHall($"Hall-{Guid.NewGuid():N}");
        var seat = hall.AddSeat("A", 1, SeatSection.Stalls, SeatType.Standard);
        dbContext.Movies.Add(movie);
        dbContext.CinemaHalls.Add(hall);
        await dbContext.SaveChangesAsync();

        var start = DateTimeOffset.UtcNow.AddHours(4);
        var screening = new Screening(movie, hall, start, start.AddMinutes(movie.DurationMinutes), price);
        dbContext.Screenings.Add(screening);
        await dbContext.SaveChangesAsync();
        return new SeededScreening(screening.Id, movie.Id, hall.Id, seat.Id);
    }

    private sealed record SeededScreening(Guid ScreeningId, Guid MovieId, Guid CinemaHallId, Guid SeatId);
}
