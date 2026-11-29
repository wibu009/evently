using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Events.GetEvents;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.GetOrganizationEvents;

/// <summary>All of an organization's events (drafts included), newest start first.</summary>
public sealed record GetOrganizationEventsQuery(Guid ActorId, Guid OrganizationId) : IQuery<IReadOnlyList<EventResponse>>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.View;
}
