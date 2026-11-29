namespace Evently.Modules.Events.IntegrationEvents.TicketTypes;

public sealed class TicketTypeModel
{
    public Guid Id { get; init; }
    public Guid EventId { get; init; }
    public string Name { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; }
    public decimal Quantity { get; init; }

    /// <summary>Most tickets of this tier one order may hold (defaults to 10 for older messages).</summary>
    public int MaxPerOrder { get; init; } = 10;
}
