using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Attendance.IntegrationEvents.Tickets;
using Evently.Modules.Ticketing.Application.Tickets.MarkTicketUsed;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Tickets;

internal sealed class TicketCheckedInIntegrationEventHandler(ISender sender) : IntegrationEventHandler<TicketCheckedInIntegrationEvent>
{
    public override async Task Handle(TicketCheckedInIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new MarkTicketUsedCommand(integrationEvent.TicketId, integrationEvent.UsedAtUtc),
            cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(MarkTicketUsedCommand), result.Error);
        }
    }
}
