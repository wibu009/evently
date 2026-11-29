using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;

#pragma warning disable CA1054 // Media URLs are transported as strings and parsed/normalised by the domain (EventMedia.Parse).

namespace Evently.Modules.Events.Application.Events.AddEventImage;

/// <summary>Adds an image or video (file URL, YouTube or Vimeo link) to the event's gallery.</summary>
public sealed record AddEventImageCommand(
    Guid ActorId,
    Guid EventId,
    string ImageUrl,
    bool SetAsCover,
    EventMediaKind? Kind = null,
    string? Caption = null) : ICommand<Guid>, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
