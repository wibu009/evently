using Evently.Common.Application.EventBus;
using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Organizations.SyncReplicas;
using Evently.Modules.Organizations.IntegrationEvents.Organizations;
using MediatR;

namespace Evently.Modules.Events.Presentation.Organizations;

internal sealed class OrganizationProfileChangedIntegrationEventHandler(ISender sender)
    : IntegrationEventHandler<OrganizationProfileChangedIntegrationEvent>
{
    public override async Task Handle(
        OrganizationProfileChangedIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        Result result = await sender.Send(
            new ApplyOrganizationProfileChangeCommand(
                integrationEvent.OrganizationId,
                integrationEvent.Name,
                integrationEvent.Slug,
                integrationEvent.Description,
                integrationEvent.Status,
                integrationEvent.VerificationRequestedAtUtc,
                integrationEvent.Layout,
                integrationEvent.Typeface,
                integrationEvent.Texture,
                integrationEvent.SurfaceStyle,
                integrationEvent.CornerStyle,
                integrationEvent.OrnamentStyle,
                integrationEvent.HeadlineStyle,
                integrationEvent.EventListStyle,
                integrationEvent.AccentColor,
                integrationEvent.BackgroundColor,
                integrationEvent.ForegroundColor,
                integrationEvent.DarkAccentColor,
                integrationEvent.DarkBackgroundColor,
                integrationEvent.DarkForegroundColor,
                integrationEvent.Tagline,
                integrationEvent.HeroBannerUrl,
                integrationEvent.LogoUrl,
                integrationEvent.WebsiteUrl,
                integrationEvent.Location,
                integrationEvent.OccurredOnUtc),
            cancellationToken);

        if (result.IsFailure)
        {
            throw new EventlyException(nameof(ApplyOrganizationProfileChangeCommand), result.Error);
        }
    }
}
