namespace Evently.Modules.Ticketing.Application.Carts;

public sealed class CartItem
{
    public Guid TicketTypeId { get; set; }

    /// <summary>Organizer selling the tier; a cart holds tickets of one organizer only.</summary>
    public Guid OrganizationId { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; }
}
