using Microsoft.JSInterop;

namespace CineTicket.Web.Services;

public sealed class UserTimeZone
{
    private bool _initialized;

    public event Action? Changed;

    public TimeZoneInfo TimeZone { get; private set; } = TimeZoneInfo.Utc;

    public async Task InitializeAsync(IJSRuntime jsRuntime)
    {
        if (_initialized)
        {
            return;
        }

        try
        {
            var timeZoneId = await jsRuntime.InvokeAsync<string>("cineTicket.getTimeZoneId");
            TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (JSException)
        {
            TimeZone = TimeZoneInfo.Utc;
        }
        catch (TimeZoneNotFoundException)
        {
            TimeZone = TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            TimeZone = TimeZoneInfo.Utc;
        }

        _initialized = true;
        Changed?.Invoke();
    }

    public DateTimeOffset ToLocalTime(DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, TimeZone);

    public DateTime ToLocalDateTime(DateTimeOffset value) => ToLocalTime(value).DateTime;

    public DateTimeOffset ToUtc(DateTime localDateTime)
    {
        var unspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(unspecified, TimeZone), TimeSpan.Zero);
    }
}
