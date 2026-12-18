using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using CineTicket.Application.Bookings.Dtos;
using CineTicket.Application.Bookings.Interfaces;
using CineTicket.Application.Common.Exceptions;
using CineTicket.Application.Common.Pagination;
using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using CineTicket.Infrastructure.Persistence;

namespace CineTicket.Infrastructure.Services;

public sealed class BookingService(CineTicketDbContext dbContext) : IBookingService
{
    public async Task<BookingDto> CreateBookingAsync(
        Guid userId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateCreateRequest(userId, request);
        var screening = await dbContext.Screenings
            .Include(item => item.Movie)
            .Include(item => item.CinemaHall)
            .FirstOrDefaultAsync(item => item.Id == request.ScreeningId, cancellationToken)
            ?? throw new ResourceNotFoundException("Screening", request.ScreeningId);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Screening(screening.Id), cancellationToken);
        await dbContext.Entry(screening).ReloadAsync(cancellationToken);
        if (!await dbContext.Movies.AnyAsync(movie => movie.Id == screening.MovieId && movie.IsActive, cancellationToken))
        {
            throw new ResourceConflictException("This screening is no longer bookable because its movie is inactive.");
        }

        if (screening.Status != ScreeningStatus.Scheduled || screening.StartTimeUtc <= DateTimeOffset.UtcNow)
        {
            throw new ResourceConflictException("This screening is no longer bookable.");
        }

        var seats = await dbContext.Seats
            .Where(seat => seat.CinemaHallId == screening.CinemaHallId && request.SeatIds.Contains(seat.Id))
            .ToListAsync(cancellationToken);
        if (seats.Count != request.SeatIds.Count)
        {
            throw new RequestValidationException("Every requested seat must belong to the screening's cinema hall.");
        }

        var requestedSeatIds = request.SeatIds.ToArray();
        if (await dbContext.Tickets.AnyAsync(ticket => ticket.ScreeningId == screening.Id &&
            requestedSeatIds.Contains(ticket.SeatId) && ticket.Status == TicketStatus.Active, cancellationToken))
        {
            throw new ResourceConflictException("One or more requested seats are already booked.");
        }

        var booking = new Booking(userId, screening, DateTimeOffset.UtcNow);
        foreach (var seatId in requestedSeatIds)
        {
            booking.AddTicket(seats.Single(seat => seat.Id == seatId), screening.BasePrice);
        }

        dbContext.Bookings.Add(booking);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsActiveTicketUniqueViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new ResourceConflictException("One or more requested seats are already booked.");
        }

        return ToDto(booking);
    }

    public Task<PagedResult<BookingDto>> GetMyBookingsAsync(Guid userId, int pageNumber, int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new RequestValidationException("Customer identity is required.");
        }

        return GetPagedBookingsAsync(new BookingQuery(pageNumber, pageSize), userId, cancellationToken);
    }

    public Task<PagedResult<BookingDto>> GetBookingsAsync(BookingQuery query, CancellationToken cancellationToken = default) =>
        GetPagedBookingsAsync(query, null, cancellationToken);

    public async Task<BookingDto> GetBookingAsync(
        Guid id,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await LoadBookingAsync(id, cancellationToken)
            ?? throw new ResourceNotFoundException("Booking", id);
        if (!isAdmin && booking.UserId != currentUserId)
        {
            throw new ResourceForbiddenException("You cannot access another customer's booking.");
        }

        return ToDto(booking);
    }

    public async Task<BookingDto> CancelBookingAsync(
        Guid id,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var booking = await LoadBookingAsync(id, cancellationToken)
            ?? throw new ResourceNotFoundException("Booking", id);
        if (booking.UserId != currentUserId)
        {
            throw new ResourceForbiddenException("You cannot cancel another customer's booking.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Screening(booking.ScreeningId), cancellationToken);
        await dbContext.Entry(booking).ReloadAsync(cancellationToken);
        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new ResourceConflictException("The booking is already cancelled.");
        }

        if (booking.Screening.StartTimeUtc <= DateTimeOffset.UtcNow)
        {
            throw new ResourceConflictException("Bookings can only be cancelled before the screening starts. Cancellation does not issue a refund.");
        }

        booking.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(booking);
    }

    public async Task<TicketDto> GetTicketAsync(
        Guid id,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(item => item.Booking)
            .Include(item => item.Screening).ThenInclude(item => item.Movie)
            .Include(item => item.Seat)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Ticket", id);
        if (!isAdmin && ticket.Booking.UserId != currentUserId)
        {
            throw new ResourceForbiddenException("You cannot access another customer's ticket.");
        }

        return new TicketDto(ticket.Id, ticket.BookingId, ticket.ScreeningId, ticket.SeatId,
            ticket.Seat.Row, ticket.Seat.Number, ticket.Screening.Movie.Title,
            ticket.Screening.StartTimeUtc, ticket.PricePaid, ticket.Status);
    }

    private async Task<PagedResult<BookingDto>> GetPagedBookingsAsync(
        BookingQuery query,
        Guid? userId,
        CancellationToken cancellationToken)
    {
        ValidateQuery(query);
        IQueryable<Booking> bookings = dbContext.Bookings.AsNoTracking();
        if (userId.HasValue)
        {
            bookings = bookings.Where(booking => booking.UserId == userId.Value);
        }

        if (query.Status.HasValue)
        {
            bookings = bookings.Where(booking => booking.Status == query.Status.Value);
        }

        if (query.ScreeningId.HasValue)
        {
            bookings = bookings.Where(booking => booking.ScreeningId == query.ScreeningId.Value);
        }

        if (query.MovieId.HasValue)
        {
            bookings = bookings.Where(booking => booking.Screening.MovieId == query.MovieId.Value);
        }

        if (query.CinemaHallId.HasValue)
        {
            bookings = bookings.Where(booking => booking.Screening.CinemaHallId == query.CinemaHallId.Value);
        }

        if (query.FromUtc.HasValue)
        {
            var from = query.FromUtc.Value.ToUniversalTime();
            bookings = bookings.Where(booking => booking.CreatedAtUtc >= from);
        }

        if (query.ToUtc.HasValue)
        {
            var to = query.ToUtc.Value.ToUniversalTime();
            bookings = bookings.Where(booking => booking.CreatedAtUtc < to);
        }

        var totalCount = await bookings.CountAsync(cancellationToken);
        var items = await bookings
            .Include(booking => booking.Screening).ThenInclude(screening => screening.Movie)
            .Include(booking => booking.Screening).ThenInclude(screening => screening.CinemaHall)
            .Include(booking => booking.Tickets).ThenInclude(ticket => ticket.Seat)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ThenBy(booking => booking.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<BookingDto>(items.Select(ToDto).ToArray(), query.PageNumber, query.PageSize, totalCount);
    }

    private Task<Booking?> LoadBookingAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Bookings
            .Include(booking => booking.Screening).ThenInclude(screening => screening.Movie)
            .Include(booking => booking.Screening).ThenInclude(screening => screening.CinemaHall)
            .Include(booking => booking.Tickets).ThenInclude(ticket => ticket.Seat)
            .FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);

    private static void ValidateCreateRequest(Guid userId, CreateBookingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (userId == Guid.Empty || request.ScreeningId == Guid.Empty)
        {
            throw new RequestValidationException("Authenticated customer and screening IDs are required.");
        }

        if (request.SeatIds is null || request.SeatIds.Count == 0)
        {
            throw new RequestValidationException("A booking must include at least one seat.");
        }

        if (request.SeatIds.Any(id => id == Guid.Empty) || request.SeatIds.Distinct().Count() != request.SeatIds.Count)
        {
            throw new RequestValidationException("Seat IDs must be valid and unique within the request.");
        }
    }

    private static void ValidateQuery(BookingQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
        {
            throw new RequestValidationException("Page number must be positive and page size must be between 1 and 100.");
        }

        if (query.FromUtc.HasValue && query.ToUtc.HasValue && query.FromUtc >= query.ToUtc)
        {
            throw new RequestValidationException("The booking date range end must be after its start.");
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new RequestValidationException("Booking status is invalid.");
        }
    }

    private static bool IsActiveTicketUniqueViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                sqlException.Errors.Cast<SqlError>().Any(error => error.Number is 2601 or 2627) &&
                sqlException.Message.Contains("IX_Tickets_ScreeningId_SeatId", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static BookingDto ToDto(Booking booking) => new(
        booking.Id,
        booking.UserId,
        booking.ScreeningId,
        booking.CreatedAtUtc,
        booking.TotalAmount,
        booking.Status,
        booking.Screening.Movie.Title,
        booking.Screening.CinemaHall.Name,
        booking.Tickets.OrderBy(ticket => ticket.Seat.Row).ThenBy(ticket => ticket.Seat.Number)
            .Select(ticket => new BookingTicketDto(ticket.Id, ticket.SeatId, ticket.Seat.Row,
                ticket.Seat.Number, ticket.Seat.Section, ticket.Seat.Type, ticket.PricePaid, ticket.Status))
            .ToArray());
}
