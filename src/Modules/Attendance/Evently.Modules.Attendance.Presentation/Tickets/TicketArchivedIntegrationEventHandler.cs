using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Tickets.VoidTicket;
using Evently.Modules.Ticketing.IntegrationEvents.Tickets;
using MediatR;

namespace Evently.Modules.Attendance.Presentation.Tickets;

internal sealed class TicketArchivedIntegrationEventHandler(ISender sender) : IntegrationEventHandler<TicketArchivedIntegrationEvent>
{
    public override async Task Handle(TicketArchivedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(new VoidTicketCommand(integrationEvent.TicketId), cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(VoidTicketCommand), result.Error);
        }
    }
}
