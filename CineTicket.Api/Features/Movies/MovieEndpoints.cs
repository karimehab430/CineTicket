using CineTicket.Application.Movies.Dtos;
using CineTicket.Application.Movies.Interfaces;

namespace CineTicket.Api.Features.Movies;

public static class MovieEndpoints
{
    public static IEndpointRouteBuilder MapMovieEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var movies = endpoints.MapGroup("/api/movies")
            .WithTags("Movies");

        movies.MapGet("", async (
            int? pageNumber,
            int? pageSize,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.GetMoviesAsync(
                pageNumber ?? 1,
                pageSize ?? 20,
                cancellationToken);

            return Results.Ok(result);
        })
        .WithName("GetMovies")
        .WithSummary("Get a page of active movies");

        movies.MapGet("/{id:guid}", async (
            Guid id,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.GetMovieAsync(id, cancellationToken);
            return Results.Ok(result);
        })
        .WithName("GetMovie")
        .WithSummary("Get an active movie by ID");

        var management = movies.MapGroup("")
            .RequireAuthorization("AdminOnly");

        management.MapPost("", async (
            MovieWriteRequest request,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.CreateMovieAsync(request, cancellationToken);
            return Results.Created($"/api/movies/{result.Id}", result);
        })
        .WithName("CreateMovie")
        .WithSummary("Create a movie");

        management.MapPut("/{id:guid}", async (
            Guid id,
            MovieWriteRequest request,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.UpdateMovieAsync(id, request, cancellationToken);
            return Results.Ok(result);
        })
        .WithName("UpdateMovie")
        .WithSummary("Update a movie");

        management.MapPatch("/{id:guid}/activate", async (
            Guid id,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.SetMovieActiveAsync(id, true, cancellationToken);
            return Results.Ok(result);
        })
        .WithName("ActivateMovie")
        .WithSummary("Activate a movie");

        management.MapPatch("/{id:guid}/deactivate", async (
            Guid id,
            IMovieCatalogService movieCatalogService,
            CancellationToken cancellationToken) =>
        {
            var result = await movieCatalogService.SetMovieActiveAsync(id, false, cancellationToken);
            return Results.Ok(result);
        })
        .WithName("DeactivateMovie")
        .WithSummary("Deactivate a movie");

        return endpoints;
    }
}
