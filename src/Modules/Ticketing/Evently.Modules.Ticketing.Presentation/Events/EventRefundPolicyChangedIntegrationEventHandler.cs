using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Ticketing.Application.Events.ChangeRefundPolicy;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Events;

internal sealed class EventRefundPolicyChangedIntegrationEventHandler(ISender sender) : IntegrationEventHandler<EventRefundPolicyChangedIntegrationEvent>
{
    public override async Task Handle(EventRefundPolicyChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ChangeEventRefundPolicyCommand(integrationEvent.EventId, (RefundPolicy)integrationEvent.RefundPolicy),
            cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ChangeEventRefundPolicyCommand), result.Error);
        }
    }
}
