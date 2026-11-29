using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Events;

namespace Evently.Modules.Ticketing.Application.Revenue.PublishSales;

internal static class EventSales
{
    internal static async Task PublishAsync(
        Order order,
        int sign,
        Guid sourceEventId,
        DateTime occurredOnUtc,
        ITicketTypeRepository ticketTypeRepository,
        IEventBus eventBus,
        CancellationToken cancellationToken)
    {
        Dictionary<Guid, decimal> perEvent = [];
        foreach (OrderItem item in order.OrderItems)
        {
            TicketType? ticketType = await ticketTypeRepository.GetAsync(item.TicketTypeId, cancellationToken);
            if (ticketType is not null)
            {
                perEvent[ticketType.EventId] = perEvent.GetValueOrDefault(ticketType.EventId) + item.Quantity;
            }
        }

        foreach ((Guid eventId, decimal quantity) in perEvent)
        {
            // Deterministic id per (source, event): a replayed domain event republishes the same message.
            var messageId = new Guid(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{sourceEventId:N}:{eventId:N}")).AsSpan(0, 16));

            await eventBus.PublishAsync(new EventTicketsSoldIntegrationEvent(messageId, occurredOnUtc, eventId, sign * quantity), cancellationToken);
        }
    }
}

internal sealed class PublishEventSalesOnOrderPaidDomainEventHandler(
    IOrderRepository orderRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventBus eventBus)
    : DomainEventHandler<OrderPaidDomainEvent>
{
    public override async Task Handle(OrderPaidDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Order? order = await orderRepository.GetAsync(domainEvent.OrderId, cancellationToken);
        if (order is not null)
        {
            await EventSales.PublishAsync(order, 1, domainEvent.Id, domainEvent.OccurredOnUtc, ticketTypeRepository, eventBus, cancellationToken);
        }
    }
}

internal sealed class PublishEventSalesOnPaymentRefundedDomainEventHandler(
    IPaymentRepository paymentRepository,
    IOrderRepository orderRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventBus eventBus)
    : DomainEventHandler<PaymentRefundedDomainEvent>
{
    public override async Task Handle(PaymentRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Payment? payment = await paymentRepository.GetAsync(domainEvent.PaymentId, cancellationToken);
        Order? order = payment is null ? null : await orderRepository.GetAsync(payment.OrderId, cancellationToken);
        if (order is not null)
        {
            await EventSales.PublishAsync(order, -1, domainEvent.Id, domainEvent.OccurredOnUtc, ticketTypeRepository, eventBus, cancellationToken);
        }
    }
}
