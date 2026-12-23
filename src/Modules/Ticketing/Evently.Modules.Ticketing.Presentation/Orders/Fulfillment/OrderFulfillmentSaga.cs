using Evently.Modules.Ticketing.IntegrationEvents.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MassTransit;

namespace Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;

/// <summary>
/// Orchestrates an order from checkout to its final outcome.
/// <code>
///                     ┌── PaymentAttemptFailed (stay, count attempts)
///  OrderCreated ─► AwaitingPayment ──PaymentSucceeded──► Paid ──TicketsIssued──► Fulfilled
///                     │                                   │                        │
///          Deadline / Cancel                         Cancel                     Cancel
///                     ▼                                   ▼                        ▼
///                 Releasing ──Released──► Expired | Canceled          Refunding ──Refunded──► Refunded
///                     │                        │
///                     └─PaymentSucceeded─► Paid └─PaymentSucceeded (late) ─► Refunding
/// </code>
/// Paid and Fulfilled also move to Refunded when every ticket was given back (see <c>OrderRefunder</c>).
/// Every step it requests is idempotent, so redelivered or duplicated messages are harmless.
/// </summary>
public sealed class OrderFulfillmentSaga : MassTransitStateMachine<OrderFulfillmentState>
{
    public OrderFulfillmentSaga()
    {
        InstanceState(s => s.CurrentState);

        // Duplicates of facts the saga has already moved past (e.g. a re-published
        // OrderCreated) are expected with at-least-once delivery.
        OnUnhandledEvent(context => context.Ignore());

        Event(() => OrderCreated, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentSucceeded, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            // The outbox may deliver this before OrderCreated: fault so the retry policy redelivers it.
            e.OnMissingInstance(m => m.Fault());
        });
        Event(() => PaymentAttemptFailed, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => PaymentDeadlineReached, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => CancellationRequested, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Fault());
        });
        Event(() => TicketsIssued, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => OrderReleased, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => OrderRefunded, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });

        Initially(
            When(OrderCreated)
                .Then(context =>
                {
                    context.Saga.CustomerId = context.Message.CustomerId;
                    context.Saga.PlacedAtUtc = context.Message.CreatedAtUtc;
                    context.Saga.PaymentDueUtc = context.Message.PaymentDueUtc;
                })
                .IfElse(
                    context => context.Message.IsPaid,
                    paid => paid
                        .Then(context => context.Saga.PaidAtUtc = context.Message.CreatedAtUtc)
                        .Publish(context => IssueTickets(context.Saga))
                        .TransitionTo(Paid),
                    unpaid => unpaid.TransitionTo(AwaitingPayment)));

        During(AwaitingPayment,
            When(PaymentAttemptFailed)
                .Then(context =>
                {
                    context.Saga.PaymentAttempts = context.Message.Attempts;
                    context.Saga.LastPaymentFailure = context.Message.Reason;
                }),
            When(PaymentSucceeded)
                .Then(context => context.Saga.PaidAtUtc = context.SentTime ?? DateTime.UtcNow)
                .Publish(context => IssueTickets(context.Saga))
                .TransitionTo(Paid),
            When(PaymentDeadlineReached)
                .Publish(context => Release(context.Saga, "Expire", "The payment window closed."))
                .TransitionTo(Releasing),
            When(CancellationRequested)
                .Then(context => context.Saga.CancellationReason = context.Message.Reason)
                .Publish(context => Release(context.Saga, "Cancel", context.Message.Reason))
                .TransitionTo(Releasing));

        During(Releasing,
            When(OrderReleased)
                .Then(context => context.Saga.ClosedAtUtc = context.SentTime ?? DateTime.UtcNow)
                .IfElse(
                    context => context.Message.Outcome == "Expired",
                    expired => expired.TransitionTo(Expired),
                    canceled => canceled.TransitionTo(Canceled)),
            // The customer paid while the release was in flight: the release handler
            // recorded the payment instead of closing the order.
            When(PaymentSucceeded)
                .IfElse(
                    context => context.Message.ArrivedAfterOrderClosed,
                    late => late
                        .Publish(context => Refund(context.Saga, "Payment arrived after the order closed."))
                        .TransitionTo(Refunding),
                    onTime => onTime
                        .Then(context => context.Saga.PaidAtUtc = context.SentTime ?? DateTime.UtcNow)
                        .Publish(context => IssueTickets(context.Saga))
                        .TransitionTo(Paid)),
            Ignore(PaymentDeadlineReached),
            Ignore(CancellationRequested),
            Ignore(PaymentAttemptFailed));

        During(Paid,
            When(TicketsIssued)
                .Then(context => context.Saga.FulfilledAtUtc = context.SentTime ?? DateTime.UtcNow)
                .TransitionTo(Fulfilled),
            // Refunded outside the saga: by the buyer, the organizer or because the event was canceled.
            When(OrderRefunded)
                .Then(context => context.Saga.ClosedAtUtc = context.SentTime ?? DateTime.UtcNow)
                .TransitionTo(Refunded),
            When(CancellationRequested)
                .Then(context => context.Saga.CancellationReason = context.Message.Reason)
                .Publish(context => Refund(context.Saga, context.Message.Reason))
                .TransitionTo(Refunding),
            Ignore(PaymentSucceeded),
            Ignore(PaymentDeadlineReached),
            Ignore(PaymentAttemptFailed));

        During(Fulfilled,
            When(OrderRefunded)
                .Then(context => context.Saga.ClosedAtUtc = context.SentTime ?? DateTime.UtcNow)
                .TransitionTo(Refunded),
            When(CancellationRequested)
                .Then(context => context.Saga.CancellationReason = context.Message.Reason)
                .Publish(context => Refund(context.Saga, context.Message.Reason))
                .TransitionTo(Refunding),
            Ignore(PaymentSucceeded),
            Ignore(TicketsIssued),
            Ignore(PaymentDeadlineReached),
            Ignore(PaymentAttemptFailed));

        During(Expired, Canceled,
            // Money captured after the seats went back on sale is returned automatically.
            When(PaymentSucceeded)
                .Publish(context => Refund(context.Saga, "Payment arrived after the order closed."))
                .TransitionTo(Refunding),
            Ignore(OrderReleased),
            Ignore(PaymentDeadlineReached),
            Ignore(CancellationRequested),
            Ignore(PaymentAttemptFailed));

        During(Refunding,
            When(OrderRefunded)
                .Then(context => context.Saga.ClosedAtUtc = context.SentTime ?? DateTime.UtcNow)
                .TransitionTo(Refunded),
            // Tickets issued just before the refund landed are voided by the refund itself.
            Ignore(TicketsIssued),
            Ignore(PaymentSucceeded),
            Ignore(CancellationRequested),
            Ignore(PaymentDeadlineReached),
            Ignore(OrderReleased),
            Ignore(PaymentAttemptFailed));

        During(Refunded,
            Ignore(OrderRefunded),
            Ignore(TicketsIssued),
            Ignore(PaymentSucceeded),
            Ignore(CancellationRequested),
            Ignore(PaymentDeadlineReached),
            Ignore(PaymentAttemptFailed));
    }

    public State AwaitingPayment { get; private set; } = null!;

    public State Releasing { get; private set; } = null!;

    public State Paid { get; private set; } = null!;

    public State Fulfilled { get; private set; } = null!;

    public State Expired { get; private set; } = null!;

    public State Canceled { get; private set; } = null!;

    public State Refunding { get; private set; } = null!;

    public State Refunded { get; private set; } = null!;

    public Event<OrderCreatedIntegrationEvent> OrderCreated { get; private set; } = null!;

    public Event<OrderPaymentSucceededIntegrationEvent> PaymentSucceeded { get; private set; } = null!;

    public Event<OrderPaymentAttemptFailedIntegrationEvent> PaymentAttemptFailed { get; private set; } = null!;

    public Event<OrderPaymentDeadlineReachedIntegrationEvent> PaymentDeadlineReached { get; private set; } = null!;

    public Event<OrderCancellationRequestedIntegrationEvent> CancellationRequested { get; private set; } = null!;

    public Event<OrderTicketsIssuedIntegrationEvent> TicketsIssued { get; private set; } = null!;

    public Event<OrderReleasedIntegrationEvent> OrderReleased { get; private set; } = null!;

    public Event<OrderRefundedIntegrationEvent> OrderRefunded { get; private set; } = null!;

    private static OrderTicketIssuanceRequestedIntegrationEvent IssueTickets(OrderFulfillmentState saga) =>
        new(Guid.CreateVersion7(), DateTime.UtcNow, saga.CorrelationId);

    private static OrderReleaseRequestedIntegrationEvent Release(OrderFulfillmentState saga, string kind, string? reason) =>
        new(Guid.CreateVersion7(), DateTime.UtcNow, saga.CorrelationId, kind, reason);

    private static OrderRefundRequestedIntegrationEvent Refund(OrderFulfillmentState saga, string? reason) =>
        new(Guid.CreateVersion7(), DateTime.UtcNow, saga.CorrelationId, reason);
}
