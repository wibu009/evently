using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Attendance.Domain.Tickets;
using Evently.Modules.Attendance.IntegrationEvents.Tickets;

namespace Evently.Modules.Attendance.Application.Tickets;

/// <summary>Ticketing has to know: a used ticket is only refunded when the organizer agrees.</summary>
internal sealed class PublishTicketCheckedInDomainEventHandler(ITicketRepository ticketRepository, IEventBus eventBus)
    : DomainEventHandler<TicketUsedDomainEvent>
{
    public override async Task Handle(TicketUsedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        if (await ticketRepository.GetAsync(domainEvent.TicketId, cancellationToken) is { UsedAtUtc: { } usedAtUtc } ticket)
        {
            await eventBus.PublishAsync(
                new TicketCheckedInIntegrationEvent(domainEvent.Id, domainEvent.OccurredOnUtc, ticket.Id, ticket.EventId, usedAtUtc),
                cancellationToken);
        }
    }
}
