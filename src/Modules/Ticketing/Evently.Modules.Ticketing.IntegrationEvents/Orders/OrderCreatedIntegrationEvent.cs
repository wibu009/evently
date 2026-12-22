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
    List<OrderItemModel> orderItems,
    Guid organizationId = default,
    decimal netPrice = 0,
    string currency = "",
    string paymentProvider = "",
    Guid? paymentConnectionId = null,
    decimal? platformFeeCollected = null)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrderId { get; init; } = orderId;

    public Guid CustomerId { get; init; } = customerId;

    public Guid OrganizationId { get; init; } = organizationId;

    public decimal TotalPrice { get; init; } = totalPrice;

    public decimal DiscountAmount { get; init; } = discountAmount;

    public decimal NetPrice { get; init; } = netPrice;

    public string Currency { get; init; } = currency;

    public string PaymentProvider { get; init; } = paymentProvider;

    public Guid? PaymentConnectionId { get; init; } = paymentConnectionId;

    public decimal? PlatformFeeCollected { get; init; } = platformFeeCollected;

    public DateTime CreatedAtUtc { get; init; } = createdAtUtc;

    /// <summary>When the payment window closes; null for orders that need no payment.</summary>
    public DateTime? PaymentDueUtc { get; init; } = paymentDueUtc;
    /// <summary>True for orders that were fully paid at checkout (e.g. a 100% promo code).</summary>
    public bool IsPaid { get; init; } = isPaid;
    public List<OrderItemModel> OrderItems { get; init; } = orderItems;
}
