using CineTicket.Application.Common.Exceptions;
using CineTicket.Application.Common.Pagination;
using CineTicket.Application.Screenings.Dtos;
using CineTicket.Application.Screenings.Interfaces;
using CineTicket.Domain.Entities;
using CineTicket.Domain.Enums;
using CineTicket.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CineTicket.Infrastructure.Services;

public sealed class ScreeningService(CineTicketDbContext dbContext) : IScreeningService
{
    public async Task<PagedResult<ScreeningDto>> GetScreeningsAsync(
        ScreeningQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);
        var screenings = ApplyFilters(dbContext.Screenings.AsNoTracking(), query);
        var totalCount = await screenings.CountAsync(cancellationToken);
        var items = await screenings
            .Include(screening => screening.Movie)
            .Include(screening => screening.CinemaHall)
            .OrderBy(screening => screening.StartTimeUtc)
            .ThenBy(screening => screening.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<ScreeningDto>(items.Select(ToDto).ToArray(), query.PageNumber, query.PageSize, totalCount);
    }

    public async Task<ScreeningDto> GetScreeningAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var screening = await LoadScreeningAsync(id, cancellationToken);
        return ToDto(screening);
    }

    public async Task<PagedResult<ScreeningDto>> GetMovieScreeningsAsync(Guid movieId, ScreeningQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Movies.AnyAsync(movie => movie.Id == movieId && movie.IsActive, cancellationToken))
        {
            throw new ResourceNotFoundException("Movie", movieId);
        }

        return await GetScreeningsAsync(query with { MovieId = movieId }, cancellationToken);
    }

    public async Task<ScreeningDto> CreateScreeningAsync(ScreeningWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateWriteRequest(request);
        var movie = await dbContext.Movies
            .FirstOrDefaultAsync(movie => movie.Id == request.MovieId && movie.IsActive, cancellationToken)
            ?? throw new ResourceNotFoundException("Active movie", request.MovieId);
        var hall = await dbContext.CinemaHalls
            .FirstOrDefaultAsync(hall => hall.Id == request.CinemaHallId, cancellationToken)
            ?? throw new ResourceNotFoundException("Cinema hall", request.CinemaHallId);

        var start = request.StartTimeUtc.ToUniversalTime();
        var end = start.AddMinutes(movie.DurationMinutes);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Hall(hall.Id), cancellationToken);
        await EnsureNoOverlapAsync(hall.Id, start, end, null, cancellationToken);

        var screening = new Screening(movie, hall, start, end, request.BasePrice);
        dbContext.Screenings.Add(screening);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(screening);
    }

    public async Task<ScreeningDto> UpdateScreeningAsync(Guid id, ScreeningWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateWriteRequest(request);
        var screening = await LoadScreeningAsync(id, cancellationToken);
        if (screening.Status != ScreeningStatus.Scheduled)
        {
            throw new ResourceConflictException("A cancelled screening cannot be updated.");
        }

        var movie = await dbContext.Movies
            .FirstOrDefaultAsync(movie => movie.Id == request.MovieId && movie.IsActive, cancellationToken)
            ?? throw new ResourceNotFoundException("Active movie", request.MovieId);
        var hall = await dbContext.CinemaHalls
            .FirstOrDefaultAsync(hall => hall.Id == request.CinemaHallId, cancellationToken)
            ?? throw new ResourceNotFoundException("Cinema hall", request.CinemaHallId);

        var start = request.StartTimeUtc.ToUniversalTime();
        var end = start.AddMinutes(movie.DurationMinutes);
        var scheduleChanged = screening.MovieId != movie.Id || screening.CinemaHallId != hall.Id ||
            screening.StartTimeUtc != start || screening.EndTimeUtc != end;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        foreach (var hallId in new[] { screening.CinemaHallId, hall.Id }.Distinct().OrderBy(value => value))
        {
            await dbContext.AcquireAppLockAsync(LockNames.Hall(hallId), cancellationToken);
        }
        await dbContext.AcquireAppLockAsync(LockNames.Screening(id), cancellationToken);

        if (scheduleChanged && await dbContext.Tickets.AnyAsync(ticket => ticket.ScreeningId == id, cancellationToken))
        {
            throw new ResourceConflictException("A screening with ticket history cannot be rescheduled or reassigned.");
        }

        await EnsureNoOverlapAsync(hall.Id, start, end, id, cancellationToken);
        screening.Update(movie, hall, start, end, request.BasePrice);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(screening);
    }

    public async Task<ScreeningDto> CancelScreeningAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var screening = await LoadScreeningAsync(id, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Hall(screening.CinemaHallId), cancellationToken);
        await dbContext.AcquireAppLockAsync(LockNames.Screening(id), cancellationToken);
        await dbContext.Entry(screening).ReloadAsync(cancellationToken);
        if (screening.Status == ScreeningStatus.Cancelled)
        {
            throw new ResourceConflictException("The screening is already cancelled.");
        }

        if (await dbContext.Tickets.AnyAsync(ticket => ticket.ScreeningId == id && ticket.Status == TicketStatus.Active,
            cancellationToken))
        {
            throw new ResourceConflictException("A screening with active tickets cannot be cancelled.");
        }

        screening.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDto(screening);
    }

    private async Task EnsureNoOverlapAsync(Guid hallId, DateTimeOffset start, DateTimeOffset end, Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var hasOverlap = await dbContext.Screenings.AnyAsync(screening =>
            screening.CinemaHallId == hallId &&
            screening.Status == ScreeningStatus.Scheduled &&
            screening.Id != excludedId &&
            screening.StartTimeUtc < end &&
            screening.EndTimeUtc > start,
            cancellationToken);
        if (hasOverlap)
        {
            throw new ResourceConflictException("The requested time overlaps another screening in this hall.");
        }
    }

    private async Task<Screening> LoadScreeningAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Screenings
            .Include(screening => screening.Movie)
            .Include(screening => screening.CinemaHall)
            .FirstOrDefaultAsync(screening => screening.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Screening", id);

    private static IQueryable<Screening> ApplyFilters(IQueryable<Screening> query, ScreeningQuery filter)
    {
        query = query.Where(screening => screening.Movie.IsActive);

        if (filter.MovieId.HasValue)
        {
            query = query.Where(screening => screening.MovieId == filter.MovieId.Value);
        }

        if (filter.CinemaHallId.HasValue)
        {
            query = query.Where(screening => screening.CinemaHallId == filter.CinemaHallId.Value);
        }

        if (filter.FromUtc.HasValue)
        {
            var from = filter.FromUtc.Value.ToUniversalTime();
            query = query.Where(screening => screening.StartTimeUtc >= from);
        }

        if (filter.ToUtc.HasValue)
        {
            var to = filter.ToUtc.Value.ToUniversalTime();
            query = query.Where(screening => screening.StartTimeUtc < to);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(screening => screening.Status == filter.Status.Value);
        }

        return query;
    }

    private static void ValidateQuery(ScreeningQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
        {
            throw new RequestValidationException("Page number must be positive and page size must be between 1 and 100.");
        }

        if (query.FromUtc.HasValue && query.ToUtc.HasValue && query.FromUtc >= query.ToUtc)
        {
            throw new RequestValidationException("The screening date range end must be after its start.");
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new RequestValidationException("Screening status is invalid.");
        }
    }

    private static void ValidateWriteRequest(ScreeningWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.MovieId == Guid.Empty || request.CinemaHallId == Guid.Empty)
        {
            throw new RequestValidationException("Movie ID and cinema hall ID are required.");
        }

        if (request.StartTimeUtc <= DateTimeOffset.UtcNow)
        {
            throw new RequestValidationException("Screening start time must be in the future.");
        }

        if (request.BasePrice <= 0 || request.BasePrice > 99_999_999.99m)
        {
            throw new RequestValidationException("Ticket price must be greater than zero and fit the configured monetary precision.");
        }
    }

    private static ScreeningDto ToDto(Screening screening) => new(
        screening.Id,
        screening.StartTimeUtc,
        screening.EndTimeUtc,
        screening.BasePrice,
        screening.Status,
        new MovieSummaryDto(screening.Movie.Id, screening.Movie.Title, screening.Movie.DurationMinutes),
        new CinemaHallSummaryDto(screening.CinemaHall.Id, screening.CinemaHall.Name));
}
