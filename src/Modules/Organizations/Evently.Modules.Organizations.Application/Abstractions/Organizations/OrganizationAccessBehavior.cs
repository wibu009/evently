using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Organizations.Application.Abstractions.Organizations;

/// <summary>
/// Tenant isolation for every organizer request on an organization: requires the actor's role in the
/// organization to grant the capability. Suspended organizations keep read access only.
/// </summary>
public sealed class OrganizationAccessBehavior<TRequest, TResponse>(
    IOrganizationAccessReader accessReader,
    [FromKeyedServices(AuditLogs.Organizations)] IAuditLog auditLog,
    IDateTimeProvider dateTimeProvider)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IOrganizationRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        (OrganizationAccessGrant? access, Guid targetId) = request switch
        {
            IOrganizationScoped scoped => (await accessReader.ForOrganizationAsync(request.ActorId, scoped.OrganizationId, cancellationToken), scoped.OrganizationId),
            _ => (null, Guid.Empty)
        };

        if (access is null || request.ActorId == Guid.Empty || !access.Role.Allows(request.RequiredCapability))
        {
            Guid? owner = access?.OrganizationId ?? (request as IOrganizationScoped)?.OrganizationId;

            await AuditAsync(request, owner, targetId, AuditOutcome.Denied, null, cancellationToken);

            return OrganizationAccess.Failure<TResponse>(OrganizationErrors.AccessDenied);
        }

        if (access.Status == OrganizationStatus.Suspended && request.RequiredCapability != OrganizationCapability.View)
        {
            await AuditAsync(request, access.OrganizationId, targetId, AuditOutcome.Denied, OrganizationErrors.Suspended.Code, cancellationToken);

            return OrganizationAccess.Failure<TResponse>(OrganizationErrors.Suspended);
        }

        TResponse response = await next(cancellationToken);

        await AuditAsync(
            request,
            access.OrganizationId,
            targetId,
            response.IsSuccess ? AuditOutcome.Succeeded : AuditOutcome.Failed,
            response.IsSuccess ? null : response.Error.Code,
            cancellationToken);

        return response;
    }

    private async Task AuditAsync(TRequest request, Guid? organizationId, Guid targetId, AuditOutcome outcome, string? detail, CancellationToken cancellationToken)
    {
        if (request is not IBaseCommand)
        {
            return;
        }

        await auditLog.RecordAsync(
            new AuditEntry(organizationId, request.ActorId, AuditAction.Of(request), targetId, outcome, detail, dateTimeProvider.UtcNow),
            cancellationToken);
    }
}
