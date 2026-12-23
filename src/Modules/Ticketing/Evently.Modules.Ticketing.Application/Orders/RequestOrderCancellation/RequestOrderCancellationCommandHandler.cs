using Evently.Common.Application.Clock;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Refunds.RequestRefund;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Orders.RequestOrderCancellation;

internal sealed class RequestOrderCancellationCommandHandler(
    IOrderRepository orderRepository,
    IEventBus eventBus,
    IDateTimeProvider dateTimeProvider,
    ISender sender)
    : ICommandHandler<RequestOrderCancellationCommand>
{
    public async Task<Result> Handle(RequestOrderCancellationCommand request, CancellationToken cancellationToken)
    {
        Order? order = await orderRepository.GetAsync(request.OrderId, cancellationToken);

        if (order is null || (request.CustomerId is not null && order.CustomerId != request.CustomerId))
        {
            return Result.Failure(OrderErrors.NotFound(request.OrderId));
        }

        Result allowed = order.Status switch
        {
            OrderStatus.Pending or OrderStatus.Paid => Result.Success(),
            OrderStatus.Canceled => Result.Failure(OrderErrors.AlreadyCanceled),
            OrderStatus.Expired => Result.Failure(OrderErrors.AlreadyExpired),
            _ => Result.Failure(OrderErrors.AlreadyRefunded)
        };

        if (allowed.IsFailure)
        {
            return allowed;
        }

        // Giving paid tickets back follows the event's refund policy, whichever button the buyer used.
        if (order.Status == OrderStatus.Paid && request.CustomerId is { } customerId)
        {
            return await sender.Send(new RequestRefundCommand(order.Id, customerId, null, request.Reason), cancellationToken);
        }

        // The saga decides between release and refund based on how far the order got.
        await eventBus.PublishAsync(
            new OrderCancellationRequestedIntegrationEvent(
                Guid.CreateVersion7(),
                dateTimeProvider.UtcNow,
                order.Id,
                request.Reason),
            cancellationToken);

        return Result.Success();
    }
}
