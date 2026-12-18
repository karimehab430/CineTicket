namespace CineTicket.Domain.Exceptions;

public sealed class DomainException(string message) : InvalidOperationException(message);
