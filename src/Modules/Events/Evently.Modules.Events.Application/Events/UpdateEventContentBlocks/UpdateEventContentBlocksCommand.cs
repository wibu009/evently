using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Events;

#pragma warning disable CA1054 // URLs are transported as strings and parsed by the domain (EventMedia).

namespace Evently.Modules.Events.Application.Events.UpdateEventContentBlocks;

/// <summary>Replaces the sections of an event page; the list order is the page order.</summary>
public sealed record UpdateEventContentBlocksCommand(
    Guid ActorId,
    Guid EventId,
    IReadOnlyList<EventContentBlockInput> Blocks) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}

public sealed record EventContentBlockInput(
    EventBlockKind Kind,
    EventBlockStyle Style,
    EventBlockTone Tone,
    bool IsVisible,
    string? Heading,
    string? Body,
    IReadOnlyList<EventContentItemInput> Items);

public sealed record EventContentItemInput(
    string Title,
    string? Subtitle,
    string? Label,
    string? Detail,
    string? ImageUrl,
    string? LinkUrl);
