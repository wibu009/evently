using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Organizations.Application.Events;
using MediatR;

namespace Evently.Modules.Organizations.Presentation.Events;

internal sealed class EventTakenDownIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<EventTakenDownIntegrationEvent>
{
    public override async Task Handle(
        EventTakenDownIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result<Guid?> syncResult = await sender.Send(
            new SyncOrganizationEventCommand(
                integrationEvent.EventId,
                OrganizationId: null,
                Status: 4,
                StartAtUtc: null,
                EndAtUtc: null,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (syncResult.IsFailure)
        {
            throw new EventlyException(nameof(SyncOrganizationEventCommand), syncResult.Error);
        }

        if (integrationEvent.SuspendOrganization || integrationEvent.BlacklistIdentities)
        {
            Result enforceResult = await sender.Send(
                new ApplyEventTakedownEnforcementCommand(
                    integrationEvent.EventId,
                    syncResult.Value,
                    integrationEvent.ModeratorId ?? Guid.Empty,
                    integrationEvent.ReasonCode ?? string.Empty,
                    integrationEvent.SuspendOrganization,
                    integrationEvent.BlacklistIdentities,
                    integrationEvent.OccurredOnUtc),
                cancellationToken);

            if (enforceResult.IsFailure)
            {
                throw new EventlyException(nameof(ApplyEventTakedownEnforcementCommand), enforceResult.Error);
            }
        }
    }
}
