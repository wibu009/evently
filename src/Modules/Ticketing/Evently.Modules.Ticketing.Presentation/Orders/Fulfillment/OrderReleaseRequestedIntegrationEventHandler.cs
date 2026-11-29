using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;

/// <summary>Saga step: close an unpaid order (gateway session canceled first).</summary>
internal sealed class OrderReleaseRequestedIntegrationEventHandler(ISender sender, IEventBus eventBus)
    : IntegrationEventHandler<OrderReleaseRequestedIntegrationEvent>
{
    public override async Task Handle(
        OrderReleaseRequestedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        ReleaseKind kind = integrationEvent.Kind == nameof(ReleaseKind.Cancel) ? ReleaseKind.Cancel : ReleaseKind.Expire;

        Result<ReleaseOutcome> result = await sender.Send(
            new ReleaseOrderCommand(integrationEvent.OrderId, kind, integrationEvent.Reason),
            cancellationToken);

        if (result.IsFailure)
        {
            // Includes "bank still processing": the inbox retries with backoff.
            throw new EventlyException(nameof(ReleaseOrderCommand), result.Error);
        }

        // Released / PaidInstead report back through the outbox (OrderExpired/OrderCanceled,
        // PaymentSucceeded). An order closed by an earlier attempt must still unblock the saga.
        if (result.Value == ReleaseOutcome.AlreadyReleased)
        {
            await eventBus.PublishAsync(
                new OrderReleasedIntegrationEvent(
                    Guid.CreateVersion7(),
                    DateTime.UtcNow,
                    integrationEvent.OrderId,
                    kind == ReleaseKind.Cancel ? "Canceled" : "Expired"),
                cancellationToken);
        }
    }
}
