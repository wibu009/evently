using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class OrganizationStatusChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationStatusChangedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationStatusChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyOrganizationStatusChangeCommand(
                integrationEvent.OrganizationId,
                integrationEvent.Status,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyOrganizationStatusChangeCommand), result.Error);
        }
    }
}
