using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;

#pragma warning disable CA1054 // The hero URL is transported as a string and parsed by the domain (EventMedia.Parse).

namespace Evently.Modules.Events.Application.Events.UpdateEventAppearance;

public sealed record UpdateEventAppearanceCommand(
    Guid ActorId,
    Guid EventId,
    EventPageLayout Layout,
    EventTypeface Typeface,
    EventTexture Texture,
    string? AccentColor,
    string? BackgroundColor,
    string? ForegroundColor,
    string? Tagline,
    string? HeroBannerUrl) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
