using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.IntegrationEvents.Events;

namespace Evently.Modules.Ticketing.Application.Revenue.PublishSales;

internal static class EventSales
{
    internal static async Task PublishAsync(
        Order order,
        Func<OrderItem, decimal> quantityOf,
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
                perEvent[ticketType.EventId] = perEvent.GetValueOrDefault(ticketType.EventId) + quantityOf(item);
            }
        }

        foreach ((Guid eventId, decimal quantity) in perEvent.Where(e => e.Value != decimal.Zero))
        {
            var messageId = new Guid(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{sourceEventId:N}:{eventId:N}")).AsSpan(0, 16));

            await eventBus.PublishAsync(new EventTicketsSoldIntegrationEvent(messageId, occurredOnUtc, eventId, quantity), cancellationToken);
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
            await EventSales.PublishAsync(order, item => item.Quantity, domainEvent.Id, domainEvent.OccurredOnUtc, ticketTypeRepository, eventBus, cancellationToken);
        }
    }
}

/// <summary>Takes back what <see cref="PublishEventSalesOnRefundStartedDomainEventHandler"/> did not count ticket by ticket.</summary>
internal sealed class PublishEventSalesOnOrderRefundedDomainEventHandler(
    IOrderRepository orderRepository,
    IOrderRefundRepository refundRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventBus eventBus)
    : DomainEventHandler<OrderRefundedDomainEvent>
{
    public override async Task Handle(OrderRefundedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Order? order = await orderRepository.GetAsync(domainEvent.OrderId, cancellationToken);
        if (order is not null)
        {
            ILookup<Guid, OrderRefundTicket> returned = (await refundRepository.GetForOrderAsync(order.Id, cancellationToken))
                .SelectMany(r => r.Tickets)
                .Where(t => t.Returned)
                .ToLookup(t => t.OrderItemId);
            await EventSales.PublishAsync(order, item => returned[item.Id].Count() - item.Quantity, domainEvent.Id, domainEvent.OccurredOnUtc, ticketTypeRepository, eventBus, cancellationToken);
        }
    }
}

/// <summary>Counts tickets given back off the event's sales (its growth-based limits and statistics).</summary>
internal sealed class PublishEventSalesOnRefundStartedDomainEventHandler(
    IOrderRepository orderRepository,
    IOrderRefundRepository refundRepository,
    ITicketTypeRepository ticketTypeRepository,
    IEventBus eventBus)
    : DomainEventHandler<OrderRefundStartedDomainEvent>
{
    public override async Task Handle(OrderRefundStartedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        OrderRefund? refund = await refundRepository.GetAsync(domainEvent.RefundId, cancellationToken);
        if (refund is null || await orderRepository.GetAsync(refund.OrderId, cancellationToken) is not { } order)
        {
            return;
        }

        ILookup<Guid, OrderRefundTicket> returned = refund.Tickets.Where(t => t.Returned).ToLookup(t => t.OrderItemId);
        await EventSales.PublishAsync(order, item => -returned[item.Id].Count(), domainEvent.Id, domainEvent.OccurredOnUtc, ticketTypeRepository, eventBus, cancellationToken);
    }
}
