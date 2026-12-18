using Microsoft.AspNetCore.Components;

namespace CineTicket.Web.Services;

public abstract class UserTimeZoneComponent : ComponentBase, IDisposable
{
    [Inject]
    protected UserTimeZone UserTimeZone { get; set; } = null!;

    protected override void OnInitialized()
    {
        UserTimeZone.Changed += OnTimeZoneChanged;
    }

    protected virtual void OnUserTimeZoneChanged()
    {
    }

    public void Dispose()
    {
        UserTimeZone.Changed -= OnTimeZoneChanged;
    }

    private void OnTimeZoneChanged()
    {
        OnUserTimeZoneChanged();
        _ = InvokeAsync(StateHasChanged);
    }
}
