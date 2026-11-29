using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

#pragma warning disable CA1054 // Image URLs are transported as validated strings by design (JSON DTOs, validated as absolute http(s) at the boundary).


namespace Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypeDesign;

public sealed record UpdateTicketTypeDesignCommand(Guid ActorId, Guid TicketTypeId, string? Color, string? BackgroundImageUrl) : ICommand, ITicketTypeScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
