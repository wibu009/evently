using Evently.Common.Application.Auditing;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.Application.Organizations.GetAuditLog;

internal sealed class GetOrganizationAuditLogQueryHandler([FromKeyedServices(AuditLogs.Ticketing)] IAuditLog auditLog)
    : IQueryHandler<GetOrganizationAuditLogQuery, IReadOnlyList<AuditEntryResponse>>
{
    public async Task<Result<IReadOnlyList<AuditEntryResponse>>> Handle(GetOrganizationAuditLogQuery request, CancellationToken cancellationToken) =>
        Result.Success(await auditLog.ForOrganizationAsync(request.OrganizationId, request.Limit, cancellationToken));
}
