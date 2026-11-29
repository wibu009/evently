namespace Evently.Modules.Events.Domain.Events;

/// <summary>Tickets sold for an event on one UTC day (replica of Ticketing sales; drives discovery ranking).</summary>
public sealed class EventSalesDay
{
    // Materialized by EF Core only; rows are upserted by the sales counter.
    public Guid EventId { get; private set; }

    public DateOnly Day { get; private set; }

    public decimal Tickets { get; private set; }
}
