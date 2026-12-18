using CineTicket.Application.Common.Exceptions;
using CineTicket.Application.Common.Pagination;
using CineTicket.Application.Movies.Dtos;
using CineTicket.Application.Movies.Interfaces;
using CineTicket.Domain.Entities;
using CineTicket.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CineTicket.Infrastructure.Services;

public sealed class MovieCatalogService(
    CineTicketDbContext dbContext) : IMovieCatalogService
{
    public async Task<PagedResult<MovieDto>> GetMoviesAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePage(pageNumber, pageSize);

        var movies = dbContext.Movies
            .AsNoTracking()
            .Where(movie => movie.IsActive)
            .OrderBy(movie => movie.Title);

        var totalCount = await movies.CountAsync(cancellationToken);
        var items = await movies
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(movie => new MovieDto(
                movie.Id,
                movie.Title,
                movie.Description,
                movie.DurationMinutes,
                movie.PosterUrl))
            .ToListAsync(cancellationToken);

        return new PagedResult<MovieDto>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<MovieDto> GetMovieAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var movie = await dbContext.Movies
            .AsNoTracking()
            .FirstOrDefaultAsync(movie => movie.Id == id && movie.IsActive, cancellationToken);

        return movie is null ? throw new ResourceNotFoundException("Movie", id) : ToDto(movie);
    }

    public async Task<MovieDto> CreateMovieAsync(
        MovieWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        var movie = new Movie(request.Title.Trim(), request.Description.Trim(), request.DurationMinutes,
            NormalizePosterUrl(request.PosterUrl));

        dbContext.Movies.Add(movie);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(movie);
    }

    public async Task<MovieDto> UpdateMovieAsync(
        Guid id,
        MovieWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        var movie = await dbContext.Movies
            .FirstOrDefaultAsync(movie => movie.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Movie", id);

        movie.UpdateDetails(request.Title.Trim(), request.Description.Trim(), request.DurationMinutes,
            NormalizePosterUrl(request.PosterUrl));
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(movie);
    }

    public async Task<MovieDto> SetMovieActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var movie = await dbContext.Movies
            .FirstOrDefaultAsync(movie => movie.Id == id, cancellationToken)
            ?? throw new ResourceNotFoundException("Movie", id);

        if (isActive)
        {
            movie.Activate();
        }
        else
        {
            movie.Deactivate();
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(movie);
    }

    private static void ValidatePage(int pageNumber, int pageSize)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 100)
        {
            throw new RequestValidationException("Page number must be positive and page size must be between 1 and 100.");
        }
    }

    private static void ValidateRequest(MovieWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 200)
        {
            throw new RequestValidationException("Title is required and must not exceed 200 characters.");
        }

        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 4000)
        {
            throw new RequestValidationException("Description is required and must not exceed 4000 characters.");
        }

        if (request.DurationMinutes <= 0)
        {
            throw new RequestValidationException("Duration must be greater than zero.");
        }

        if (request.PosterUrl is not null &&
            (!Uri.TryCreate(request.PosterUrl, UriKind.Absolute, out var posterUri) ||
             (posterUri.Scheme != Uri.UriSchemeHttp && posterUri.Scheme != Uri.UriSchemeHttps) ||
             request.PosterUrl.Length > 2048))
        {
            throw new RequestValidationException("Poster URL must be an absolute HTTP or HTTPS URL no longer than 2048 characters.");
        }
    }

    private static string? NormalizePosterUrl(string? posterUrl) => posterUrl?.Trim();

    private static MovieDto ToDto(Movie movie) => new(
        movie.Id,
        movie.Title,
        movie.Description,
        movie.DurationMinutes,
        movie.PosterUrl);
}
