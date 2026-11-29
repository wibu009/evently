using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Events;

public sealed class TicketType : Entity
{
    private TicketType() { }
    
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal AvailableQuantity { get; private set; }

    /// <summary>Most tickets of this tier one order may hold (replicated from the Events module).</summary>
    public int MaxPerOrder { get; private set; } = DefaultMaxPerOrder;

    public const int DefaultMaxPerOrder = 10;

    public static TicketType Create(
        Guid id,
        Guid eventId,
        string name,
        decimal price,
        string currency,
        decimal quantity,
        int maxPerOrder = DefaultMaxPerOrder)
    {
        var ticketType = new TicketType
        {
            Id = id,
            EventId = eventId,
            Name = name,
            Price = price,
            Currency = currency,
            Quantity = quantity,
            AvailableQuantity = quantity,
            MaxPerOrder = maxPerOrder > 0 ? maxPerOrder : DefaultMaxPerOrder
        };
        
        return ticketType;
    }
    
    public void UpdateMaxPerOrder(int maxPerOrder)
    {
        if (maxPerOrder > 0)
        {
            MaxPerOrder = maxPerOrder;
        }
    }

    /// <summary>Whether one order may hold <paramref name="quantity"/> tickets of this tier.</summary>
    public Result CheckOrderLimit(decimal quantity) =>
        quantity > MaxPerOrder ? Result.Failure(TicketTypeErrors.MaxPerOrderExceeded(Name, MaxPerOrder)) : Result.Success();

    public void UpdatePrice(decimal price)
    {
        if (Price == price)
        {
            return;
        }
        
        Price = price;
    }

    public Result UpdateQuantity(decimal quantity)
    {
        if (quantity <= decimal.Zero)
        {
            return Result.Failure(TicketTypeErrors.InvalidQuantity);
        }

        if (AvailableQuantity < quantity)
        {
            return Result.Failure(TicketTypeErrors.NotEnoughQuantity(AvailableQuantity));
        }

        AvailableQuantity -= quantity;

        if (AvailableQuantity == decimal.Zero)
        {
            RaiseDomainEvent(new TicketTypeSoldOutDomainEvent(Id));
        }

        return Result.Success();
    }

    /// <summary>
    /// Returns previously reserved or refunded tickets back into the sellable inventory.
    /// Used as the compensation step of the order fulfillment saga when orders
    /// are canceled or expire without a successful payment.
    /// </summary>
    public Result Restock(decimal quantity)
    {
        if (quantity <= decimal.Zero)
        {
            return Result.Failure(TicketTypeErrors.InvalidQuantity);
        }

        if (AvailableQuantity + quantity > Quantity)
        {
            return Result.Failure(TicketTypeErrors.InvalidRestockQuantity(Quantity - AvailableQuantity));
        }

        AvailableQuantity += quantity;

        RaiseDomainEvent(new TicketTypeRestockedDomainEvent(Id, quantity));

        return Result.Success();
    }
}
