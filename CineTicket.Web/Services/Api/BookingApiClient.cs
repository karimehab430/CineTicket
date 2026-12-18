using CineTicket.Web.Models;

namespace CineTicket.Web.Services.Api;

public sealed class BookingApiClient(ApiRequestClient api)
{
    public Task<BookingDto> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default) =>
        api.PostAsync<BookingDto>("api/bookings", request, cancellationToken);

    public Task<PagedResult<BookingDto>> GetMyBookingsAsync(int pageNumber = 1, int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        api.GetAsync<PagedResult<BookingDto>>($"api/bookings/me?pageNumber={pageNumber}&pageSize={pageSize}", cancellationToken);

    public Task<PagedResult<BookingDto>> GetBookingsAsync(BookingQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = ApiQueryString.Build(new Dictionary<string, string?>
        {
            ["pageNumber"] = query.PageNumber.ToString(),
            ["pageSize"] = query.PageSize.ToString(),
            ["status"] = query.Status?.ToString(),
            ["screeningId"] = ApiQueryString.Value(query.ScreeningId),
            ["movieId"] = ApiQueryString.Value(query.MovieId),
            ["cinemaHallId"] = ApiQueryString.Value(query.CinemaHallId),
            ["fromUtc"] = ApiQueryString.Date(query.FromUtc),
            ["toUtc"] = ApiQueryString.Date(query.ToUtc)
        });
        return api.GetAsync<PagedResult<BookingDto>>($"api/bookings{parameters}", cancellationToken);
    }

    public Task<BookingDto> GetBookingAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<BookingDto>($"api/bookings/{id:D}", cancellationToken);

    public Task<BookingDto> CancelBookingAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.PostAsync<BookingDto>($"api/bookings/{id:D}/cancel", cancellationToken);

    public Task<TicketDto> GetTicketAsync(Guid id, CancellationToken cancellationToken = default) =>
        api.GetAsync<TicketDto>($"api/tickets/{id:D}", cancellationToken);
}
