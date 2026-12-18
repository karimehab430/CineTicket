using CineTicket.Web.Models;

namespace CineTicket.Web.Services;

public sealed class BookingFlowState
{
    public Guid? ScreeningId { get; private set; }
    public HashSet<Guid> SeatIds { get; private set; } = [];

    public void SetSelection(Guid screeningId, IEnumerable<Guid> seatIds)
    {
        ScreeningId = screeningId;
        SeatIds = seatIds.ToHashSet();
    }

    public void Clear()
    {
        ScreeningId = null;
        SeatIds.Clear();
    }
}
