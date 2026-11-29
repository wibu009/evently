using Evently.Common.Application.EventBus;

namespace Evently.Modules.Ticketing.IntegrationEvents.Orders;

public sealed class OrderCreatedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid orderId,
    Guid customerId,
    decimal totalPrice,
    decimal discountAmount,
    DateTime createdAtUtc,
    DateTime? paymentDueUtc,
    bool isPaid,
    List<OrderItemModel> orderItems)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public Guid CustomerId { get; init; } = customerId;

    public decimal TotalPrice { get; init; } = totalPrice;

    public decimal DiscountAmount { get; init; } = discountAmount;

    public DateTime CreatedAtUtc { get; init; } = createdAtUtc;

    /// <summary>When the payment window closes; null for orders that need no payment.</summary>
    public DateTime? PaymentDueUtc { get; init; } = paymentDueUtc;
    /// <summary>True for orders that were fully paid at checkout (e.g. a 100% promo code).</summary>
    public bool IsPaid { get; init; } = isPaid;
    public List<OrderItemModel> OrderItems { get; init; } = orderItems;
}
