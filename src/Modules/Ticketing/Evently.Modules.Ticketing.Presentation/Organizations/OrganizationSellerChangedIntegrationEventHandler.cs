using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Organizations.ApplySellerChange;
using MediatR;

namespace Evently.Modules.Ticketing.Presentation.Organizations;

internal sealed class OrganizationSellerChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationSellerChangedIntegrationEvent>
{
    public override async Task Handle(OrganizationSellerChangedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var seller = new SellerSnapshot(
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
            string.IsNullOrWhiteSpace(integrationEvent.TimeZone) ? "UTC" : integrationEvent.TimeZone);

        Result result = await sender.Send(new ApplySellerChangeCommand(seller, integrationEvent.OccurredOnUtc), cancellationToken);
        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplySellerChangeCommand), result.Error);
        }
    }
}
