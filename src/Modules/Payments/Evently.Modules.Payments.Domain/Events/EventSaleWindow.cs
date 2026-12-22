namespace Evently.Modules.Payments.Domain.Events;

/// <summary>
/// Read-only replica of published event sale windows owned by Events; used to enforce the
/// connection-replacement cooldown while an organization has future events on sale.
/// </summary>
public sealed class EventSaleWindow
{
    public Guid EventId { get; private set; }

    public Guid OrganizationId { get; private set; }

    public DateTime StartAtUtc { get; private set; }

    public bool Canceled { get; private set; }

    public bool TakenDown { get; private set; }
}
