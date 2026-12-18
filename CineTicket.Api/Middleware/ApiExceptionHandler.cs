using System.Diagnostics;
using CineTicket.Application.Common.Exceptions;
using CineTicket.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CineTicket.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        var (status, title, detail) = exception switch
        {
            RequestValidationException validation => (StatusCodes.Status400BadRequest, "Invalid request", validation.Message),
            AuthenticationFailureException => (StatusCodes.Status401Unauthorized, "Authentication failed", "The supplied credentials are invalid."),
            ResourceForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden", "You are not allowed to perform this operation."),
            ResourceNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", exception.Message),
            ResourceConflictException conflict => (StatusCodes.Status409Conflict, "Conflict", conflict.Message),
            ArgumentNullException => (StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred."),
            DomainException conflict => (StatusCodes.Status409Conflict, "Conflict", conflict.Message),
            ArgumentException argument => (StatusCodes.Status400BadRequest, "Invalid request", argument.Message),
            _ => (StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred.")
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled API exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("API request failed with {StatusCode} for {Method} {Path}: {ErrorType}",
                status, httpContext.Request.Method, httpContext.Request.Path, exception.GetType().Name);
        }

        var problem = status == StatusCodes.Status400BadRequest && exception is RequestValidationException
            ? new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["request"] = [detail]
            })
            : new ProblemDetails { Detail = detail };
        problem.Status = status;
        problem.Title = title;
        problem.Instance = httpContext.Request.Path;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
