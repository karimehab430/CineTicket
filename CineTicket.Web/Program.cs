using CineTicket.Web.Components;
using CineTicket.Web.Services.Api;
using CineTicket.Web.Services.Authentication;
using CineTicket.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiBaseAddress))
{
    throw new InvalidOperationException("Configure an absolute API origin using Api:BaseUrl.");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpClient("CineTicketApi", client =>
{
    client.BaseAddress = apiBaseAddress;
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<ApiRequestClient>(services => new ApiRequestClient(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("CineTicketApi"),
    services.GetRequiredService<CineTicket.Web.Services.Authentication.IAccessTokenStore>()));
builder.Services.AddScoped<MovieApiClient>();
builder.Services.AddScoped<ScreeningApiClient>();
builder.Services.AddScoped<BookingApiClient>();
builder.Services.AddScoped<AdminApiClient>();
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<BookingFlowState>();
builder.Services.AddScoped<UserTimeZone>();
builder.Services.AddScoped<IAccessTokenStore, CircuitAccessTokenStore>();
builder.Services.AddScoped<CineTicketAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(services =>
    services.GetRequiredService<CineTicketAuthenticationStateProvider>());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AllowAnonymous();

app.Run();
