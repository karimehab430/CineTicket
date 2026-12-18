namespace CineTicket.Application.Common.Exceptions;

public sealed class AuthenticationFailureException()
    : Exception("The supplied credentials are invalid.");
