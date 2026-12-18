using CineTicket.Application.Bookings.Dtos;
using CineTicket.Application.Common.Pagination;

namespace CineTicket.Application.Bookings.Interfaces;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(
        Guid userId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetMyBookingsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetBookingsAsync(
        BookingQuery query,
        CancellationToken cancellationToken = default);

    Task<BookingDto> GetBookingAsync(
        Guid id,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<BookingDto> CancelBookingAsync(
        Guid id,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    Task<TicketDto> GetTicketAsync(
        Guid id,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
