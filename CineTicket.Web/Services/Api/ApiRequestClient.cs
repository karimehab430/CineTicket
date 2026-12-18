using System.Net;
using System.Net.Http.Json;
using CineTicket.Web.Models;
using CineTicket.Web.Services.Authentication;

namespace CineTicket.Web.Services.Api;

public sealed class ApiRequestClient(HttpClient httpClient, IAccessTokenStore tokenStore)
{
    public Task<T> GetAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, uri, null, cancellationToken);

    public Task<T> PostAsync<T>(string uri, object request, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, uri, request, cancellationToken);

    public Task<T> PostAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, uri, null, cancellationToken);

    public Task<T> PutAsync<T>(string uri, object request, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Put, uri, request, cancellationToken);

    public Task<T> PatchAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Patch, uri, null, cancellationToken);

    public async Task<T> SendAsync<T>(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        AddBearerToken(request);
        using var response = await SendRequestAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new ApiException(HttpStatusCode.BadGateway, "Invalid API response", "The API returned an empty response.");
    }

    private async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                tokenStore.Clear();
            }

            return response;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(HttpStatusCode.GatewayTimeout, "Request timed out",
                "The CineTicket API took too long to respond. Please try again.");
        }
        catch (HttpRequestException)
        {
            throw new ApiException(HttpStatusCode.ServiceUnavailable, "Service unavailable",
                "The CineTicket API could not be reached. Check the API service and try again.");
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiProblemDetails? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ApiProblemDetails>(cancellationToken);
        }
        catch (System.Text.Json.JsonException)
        {
        }

        throw new ApiException(response.StatusCode,
            problem?.Title ?? "Request failed",
            problem?.Detail ?? "The CineTicket API rejected the request.");
    }

    private void AddBearerToken(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(tokenStore.AccessToken))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenStore.AccessToken);
        }
    }
}
