using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;

#pragma warning disable CA1054 // The venue map URL is parsed and normalised by the domain.

namespace Evently.Modules.Events.Application.Events.UpdateEventVenue;

public sealed record UpdateEventVenueCommand(
    Guid ActorId,
    Guid EventId,
    string? VenueName,
    double? Latitude,
    double? Longitude,
    string? VenueMapUrl) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
