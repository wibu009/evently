using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Events;
using Evently.Modules.Ticketing.Domain.Orders;

namespace Evently.Modules.Ticketing.Application.Tickets.CreateTicketBatch;

/// <summary>An event was canceled while tickets for it were being issued: they are taken back right away.</summary>
internal sealed class RefundClosedEventsOnTicketsIssuedDomainEventHandler(EventOrderCloser orderCloser)
    : DomainEventHandler<OrderTicketsIssuedDomainEvent>
{
    public override async Task Handle(OrderTicketsIssuedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result result = await orderCloser.RefundAsync(domainEvent.OrderId, cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(RefundClosedEventsOnTicketsIssuedDomainEventHandler), result.Error);
        }
    }
}
