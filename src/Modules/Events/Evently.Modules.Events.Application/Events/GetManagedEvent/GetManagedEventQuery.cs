using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Events.GetManagedEvent;

/// <summary>An event as its organization sees it (drafts included). Only members of the owning organization.</summary>
public sealed record GetManagedEventQuery(Guid ActorId, Guid EventId) : IQuery<EventResponse>, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.View;
}
