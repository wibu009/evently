using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class OrganizationSellerAgreementAcceptedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationSellerAgreementAcceptedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationSellerAgreementAcceptedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplySellerAgreementAcceptanceCommand(
                integrationEvent.AcceptanceId,
                integrationEvent.OrganizationId,
                integrationEvent.Version,
                integrationEvent.AgreementTextSha256,
                integrationEvent.AcceptedBy,
                integrationEvent.AcceptedAtUtc,
                integrationEvent.ClientIp,
                integrationEvent.UserAgent,
                integrationEvent.SellerSnapshotJson),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplySellerAgreementAcceptanceCommand), result.Error);
        }
    }
}
