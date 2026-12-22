using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations;

internal sealed class OrganizationSellerAgreementAcceptedDomainEventHandler(
    IOrganizationRepository organizationRepository,
    IEventBus eventBus)
    : DomainEventHandler<OrganizationSellerAgreementAcceptedDomainEvent>
{
    public override async Task Handle(OrganizationSellerAgreementAcceptedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        SellerAgreementAcceptance? acceptance = await organizationRepository.GetAgreementAcceptanceAsync(domainEvent.AcceptanceId, cancellationToken);
        if (acceptance is null)
        {
            return;
        }

        await eventBus.PublishAsync(
            new OrganizationSellerAgreementAcceptedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                acceptance.Id,
                acceptance.OrganizationId,
                acceptance.Version,
                acceptance.AgreementTextSha256,
                acceptance.AcceptedBy,
                acceptance.AcceptedAtUtc,
                acceptance.ClientIp,
                acceptance.UserAgent,
                acceptance.SellerSnapshot),
            cancellationToken);
    }
}
