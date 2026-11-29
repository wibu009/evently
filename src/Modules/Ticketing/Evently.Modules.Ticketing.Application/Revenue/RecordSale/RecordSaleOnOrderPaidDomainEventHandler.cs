using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Orders;
using MediatR;

namespace Evently.Modules.Ticketing.Application.Revenue.RecordSale;

internal sealed class RecordSaleOnOrderPaidDomainEventHandler(ISender sender) : DomainEventHandler<OrderPaidDomainEvent>
{
    public override async Task Handle(OrderPaidDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new RecordSaleCommand(domainEvent.OrderId), cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RecordSaleCommand), result.Error);
        }
    }
}
