namespace Evently.Modules.Ticketing.Application.Orders.GetOrder;

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string Status,
    decimal TotalPrice,
    decimal DiscountAmount,
    string Currency,
    DateTime CreatedAtUtc)
{
    public List<OrderItemResponse> OrderItems { get; set; } = [];

    /// <summary>When the payment window closes (pending orders).</summary>
    public DateTime? PaymentDueUtc { get; set; }

    /// <summary>The fulfilment saga's state, e.g. AwaitingPayment, Fulfilled, Refunded.</summary>
    public string? FulfillmentState { get; set; }

    public OrderPaymentSummary? Payment { get; set; }
}

public sealed class OrderPaymentSummary
{
    public Guid PaymentId { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int FailedAttempts { get; init; }

    public string? FailureReason { get; init; }

    public decimal AmountRefunded { get; init; }
}
