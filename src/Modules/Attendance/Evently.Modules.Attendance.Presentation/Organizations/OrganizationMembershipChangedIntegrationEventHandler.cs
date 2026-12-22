using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Organizations.ApplyMembershipChange;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Attendance.Presentation.Organizations;

internal sealed class OrganizationMembershipChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationMembershipChangedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationMembershipChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyMembershipChangeCommand(
                integrationEvent.OrganizationId,
                integrationEvent.UserId,
                integrationEvent.Role,
                integrationEvent.IsMember,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyMembershipChangeCommand), result.Error);
        }
    }
}
