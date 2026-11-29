using Evently.Common.Application.Auditing;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;

namespace Evently.Modules.Events.Application.Organizations.GetAuditLog;

/// <summary>Who did what in the organization (owners only).</summary>
public sealed record GetOrganizationAuditLogQuery(Guid ActorId, Guid OrganizationId, int Limit = 200)
    : IQuery<IReadOnlyList<AuditEntryResponse>>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}
