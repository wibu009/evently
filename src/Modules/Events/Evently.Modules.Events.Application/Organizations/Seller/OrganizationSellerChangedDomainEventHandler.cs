using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationEvents.Organizations;

namespace Evently.Modules.Events.Application.Organizations.Seller;

internal sealed class OrganizationSellerChangedDomainEventHandler(IOrganizationRepository organizationRepository, IEventBus eventBus)
    : DomainEventHandler<OrganizationSellerChangedDomainEvent>
{
    public override async Task Handle(OrganizationSellerChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        // Publishes the state as it is now: Ticketing applies it last-writer-wins on the occurrence time.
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
