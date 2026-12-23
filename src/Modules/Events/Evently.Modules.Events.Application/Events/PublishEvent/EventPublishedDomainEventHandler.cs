using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationEvents;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;
using MediatR;

namespace Evently.Modules.Events.Application.Events.PublishEvent;

internal sealed class EventPublishedDomainEventHandler(ISender sender, IEventBus eventBus) : DomainEventHandler<EventPublishedDomainEvent>
{
    public override async Task Handle(EventPublishedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Result<EventResponse> result = await sender.Send(new GetEventQuery(domainEvent.EventId), cancellationToken);
        
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(GetEventQuery), result.Error);
        }
        
        await eventBus.PublishAsync(
            new EventPublishedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                result.Value.Id,
                result.Value.OrganizationId,
                result.Value.Title,
                result.Value.Description,
                result.Value.Location,
                result.Value.StartAtUtc,
                result.Value.EndAtUtc,
                [.. result.Value.TicketTypes.Select(t => new TicketTypeModel
                {
                    Id = t.TicketTypeId,
                    EventId = result.Value.Id,
                    Name = t.Name,
                    Price = t.Price,
                    Currency = t.Currency,
                    Quantity = t.Quantity,
                    MaxPerOrder = t.MaxPerOrder
                })])
            {
                SalesHeldForReview = domainEvent.SalesHeldForReview,
                RefundPolicy = (int)Enum.Parse<RefundPolicy>(result.Value.RefundPolicy)
            },
            cancellationToken);
    }
}
