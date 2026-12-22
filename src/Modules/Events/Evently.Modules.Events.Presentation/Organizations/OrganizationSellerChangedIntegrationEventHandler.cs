using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class OrganizationSellerChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationSellerChangedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationSellerChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyOrganizationSellerChangeCommand(
                integrationEvent.OrganizationId,
                integrationEvent.OrganizationName,
                integrationEvent.EntityType,
                integrationEvent.LegalName,
                integrationEvent.CountryCode,
                integrationEvent.TaxId,
                integrationEvent.Address,
                integrationEvent.BillingEmail,
                integrationEvent.VatRegistered,
                integrationEvent.AcceptedAgreementVersion,
                integrationEvent.TimeZone,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyOrganizationSellerChangeCommand), result.Error);
        }
    }
}
