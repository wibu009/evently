using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Domain.TicketTypes;

#pragma warning disable CA1054, CA1056 // Perk image URLs are parsed and normalised by the domain.

namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDetails;

public sealed record UpdateTicketTypeDetailsCommand(
    Guid ActorId,
    Guid TicketTypeId,
    string? Description,
    string? Zone,
    decimal? CompareAtPrice,
    int MaxPerOrder,
    IReadOnlyList<TicketPerkInput> Perks) : ICommand, ITicketTypeScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}

public sealed record TicketPerkInput(TicketPerkKind Kind, string Title, string? Detail, string? ImageUrl);
