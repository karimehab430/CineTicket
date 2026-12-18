namespace CineTicket.Web.Services.Api;

internal static class ApiQueryString
{
    public static string Build(IEnumerable<KeyValuePair<string, string?>> parameters)
    {
        var values = parameters
            .Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value!)}")
            .ToArray();
        return values.Length == 0 ? string.Empty : $"?{string.Join("&", values)}";
    }

    public static string Value<T>(T? value) where T : struct => value?.ToString() ?? string.Empty;

    public static string Date(DateTimeOffset? value) => value?.ToUniversalTime().ToString("O") ?? string.Empty;
}
