using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class OrganizationMembershipChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationMembershipChangedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationMembershipChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyOrganizationMembershipChangeCommand(
                integrationEvent.OrganizationId,
                integrationEvent.UserId,
                integrationEvent.Role,
                integrationEvent.IsMember,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyOrganizationMembershipChangeCommand), result.Error);
        }
    }
}
