using System.Net;

namespace CineTicket.Web.Services.Api;

public sealed class ApiException(HttpStatusCode statusCode, string title, string detail)
    : Exception(detail)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string Title { get; } = title;
    public string Detail { get; } = detail;
}
