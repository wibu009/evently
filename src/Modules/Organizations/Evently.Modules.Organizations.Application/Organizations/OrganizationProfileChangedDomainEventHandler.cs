using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations;

internal sealed class OrganizationProfileChangedDomainEventHandler(
    IOrganizationRepository organizationRepository,
    IEventBus eventBus)
    : DomainEventHandler<OrganizationProfileChangedDomainEvent>
{
    public override async Task Handle(OrganizationProfileChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Organization? organization = await organizationRepository.GetAsync(domainEvent.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return;
        }

        await eventBus.PublishAsync(
            new OrganizationProfileChangedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                organization.Id,
                organization.Name,
                organization.Slug,
                organization.Description,
                organization.Status,
                organization.VerificationRequestedAtUtc,
                organization.Layout,
                organization.Typeface,
                organization.Texture,
                organization.SurfaceStyle,
                organization.CornerStyle,
                organization.OrnamentStyle,
                organization.HeadlineStyle,
                organization.EventListStyle,
                organization.AccentColor,
                organization.BackgroundColor,
                organization.ForegroundColor,
                organization.DarkAccentColor,
                organization.DarkBackgroundColor,
                organization.DarkForegroundColor,
                organization.Tagline,
                organization.HeroBannerUrl,
                organization.LogoUrl,
                organization.WebsiteUrl,
                organization.Location),
            cancellationToken);
    }
}
