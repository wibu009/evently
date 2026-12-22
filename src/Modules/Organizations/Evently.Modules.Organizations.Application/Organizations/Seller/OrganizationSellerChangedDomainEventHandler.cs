using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.Seller;

internal sealed class OrganizationSellerChangedDomainEventHandler(IOrganizationRepository organizationRepository, IEventBus eventBus)
    : DomainEventHandler<OrganizationSellerChangedDomainEvent>
{
    public override async Task Handle(OrganizationSellerChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Organization? organization = await organizationRepository.GetAsync(domainEvent.OrganizationId, cancellationToken);
        if (organization?.Seller is not { } seller)
        {
            return;
        }

        await eventBus.PublishAsync(
            new OrganizationSellerChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                organization.Id,
                organization.Name,
                (int)seller.EntityType,
                seller.LegalName,
                seller.CountryCode,
                seller.TaxId,
                seller.Address,
                seller.BillingEmail,
                seller.VatRegistered,
                organization.SellerAgreementVersion,
                seller.TimeZone),
            cancellationToken);
    }
}
