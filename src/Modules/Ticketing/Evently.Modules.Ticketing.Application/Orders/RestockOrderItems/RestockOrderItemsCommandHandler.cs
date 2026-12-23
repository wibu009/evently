using System.Data.Common;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Domain.Orders;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Orders.RestockOrderItems;

/// <summary>
/// The compensation step of the order fulfillment saga: releases the ticket inventory that was
/// reserved by an order when the order is canceled, expires, or is refunded. Places of tickets that were
/// given back one by one went on sale again at that moment and are left out.
/// </summary>
internal sealed class RestockOrderItemsCommandHandler(
    OrderRefunder refunder,
    IUnitOfWork unitOfWork,
    ILogger<RestockOrderItemsCommandHandler> logger)
    : ICommandHandler<RestockOrderItemsCommand>
{
    public async Task<Result> Handle(RestockOrderItemsCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder? current = await refunder.LockAsync(request.OrderId, cancellationToken);
        if (current is null)
        {
            return Result.Failure(OrderErrors.NotFound(request.OrderId));
        }

        foreach (OrderItem orderItem in current.Order.OrderItems.OrderBy(i => i.TicketTypeId))
        {
            decimal quantity = orderItem.Quantity - current.ReturnedOf(orderItem.Id);
            if (quantity <= decimal.Zero)
            {
                continue;
            }

            Result result = await refunder.RestockAsync(orderItem.TicketTypeId, quantity, cancellationToken);
            if (result.IsFailure)
            {
                logger.LogError(
                    "Failed to restock {Quantity} ticket(s) of type {TicketTypeId} for order {OrderId}: {Error}",
                    quantity,
                    orderItem.TicketTypeId,
                    current.Order.Id,
                    result.Error.Description);

                return Result.Failure(result.Error);
            }
        }

        await refunder.CommitAsync(transaction, cancellationToken);

        return Result.Success();
    }
}
