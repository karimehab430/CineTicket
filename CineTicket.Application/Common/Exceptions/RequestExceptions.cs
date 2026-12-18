namespace CineTicket.Application.Common.Exceptions;

public sealed class ResourceNotFoundException(string resourceName, Guid id)
    : Exception($"{resourceName} '{id}' was not found.");

public sealed class RequestValidationException(string message)
    : Exception(message);

public sealed class ResourceConflictException(string message)
    : Exception(message);

public sealed class ResourceForbiddenException(string message)
    : Exception(message);
