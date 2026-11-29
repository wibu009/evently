using MassTransit;

namespace Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;

/// <summary>Persisted state of one order's fulfilment saga (correlated by order id).</summary>
public sealed class OrderFulfillmentState : SagaStateMachineInstance
{
    /// <summary>The order id.</summary>
    public Guid CorrelationId { get; set; }

    public string CurrentState { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public DateTime PlacedAtUtc { get; set; }

    public DateTime? PaymentDueUtc { get; set; }

    public int PaymentAttempts { get; set; }

    public string? LastPaymentFailure { get; set; }

    public DateTime? PaidAtUtc { get; set; }

    public DateTime? FulfilledAtUtc { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    /// <summary>Optimistic concurrency token (mapped to PostgreSQL <c>xmin</c>).</summary>
    public uint RowVersion { get; set; }
}
