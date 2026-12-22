using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Orders.GetOrder;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.IntegrationEvents.Orders;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Orders.CreateOrder;

internal sealed class OrderCreatedDomainEventHandler(
    ISender sender,
    IOrderRepository orderRepository,
    IOrderPaymentReplicaStore paymentReplicaStore,
    IEventBus eventBus) : DomainEventHandler<OrderCreatedDomainEvent>
{
    public override async Task Handle(OrderCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result<OrderResponse> result = await sender.Send(new GetOrderQuery(domainEvent.OrderId), cancellationToken);

        if (!result.IsSuccess)
        {
            throw new EventlyException(nameof(GetOrderQuery), result.Error);
        }

        Order? order = await orderRepository.GetAsync(domainEvent.OrderId, cancellationToken);
        OrderPaymentReplica? payment = await paymentReplicaStore.GetForOrderAsync(domainEvent.OrderId, cancellationToken);

        decimal netPrice = order?.NetPrice ?? decimal.Max(decimal.Zero, result.Value.TotalPrice - result.Value.DiscountAmount);

        await eventBus.PublishAsync(
            new OrderCreatedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                result.Value.Id,
                result.Value.CustomerId,
                result.Value.TotalPrice,
                result.Value.DiscountAmount,
                result.Value.CreatedAtUtc,
                result.Value.PaymentDueUtc,
                result.Value.Status == "Paid",
                result.Value.OrderItems.Select(oi => new OrderItemModel
                {
                    Id = oi.OrderItemId,
                    OrderId = result.Value.Id,
                    TicketTypeId = oi.TicketTypeId,
                    Price = oi.Price,
                    UnitPrice = oi.UnitPrice,
                    Currency = oi.Currency,
                    Quantity = oi.Quantity
                }).ToList(),
                order?.OrganizationId ?? Guid.Empty,
                netPrice,
                result.Value.Currency,
                payment?.Provider ?? string.Empty,
                payment?.PaymentConnectionId,
                payment?.PlatformFeeCollected),
            cancellationToken);
    }
}
