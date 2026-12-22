using Evently.Common.Application.Auditing;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Organizations.Application.Organizations.GetAuditLog;

/// <summary>Who did what to the organization itself (owners only).</summary>
public sealed record GetOrganizationOrgAuditLogQuery(Guid ActorId, Guid OrganizationId, int Limit = 200)
    : IQuery<IReadOnlyList<AuditEntryResponse>>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

internal sealed class GetOrganizationOrgAuditLogQueryHandler([FromKeyedServices(AuditLogs.Organizations)] IAuditLog auditLog)
    : IQueryHandler<GetOrganizationOrgAuditLogQuery, IReadOnlyList<AuditEntryResponse>>
{
    public async Task<Result<IReadOnlyList<AuditEntryResponse>>> Handle(GetOrganizationOrgAuditLogQuery request, CancellationToken cancellationToken) =>
        Result.Success(await auditLog.ForOrganizationAsync(request.OrganizationId, request.Limit, cancellationToken));
}
