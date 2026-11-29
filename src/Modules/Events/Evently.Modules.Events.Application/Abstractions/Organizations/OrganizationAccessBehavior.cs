using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Events.Application.Abstractions.Organizations;

/// <summary>
/// Tenant isolation for every organizer request: resolves the organization owning the target
/// (organization, event or ticket tier), then requires the actor's role to grant the capability.
/// Unknown, foreign and forbidden targets all answer the same "not found", so ids cannot be probed.
/// Suspended organizations keep read access only. Every organizer command (allowed or not) is audited.
/// </summary>
public sealed class OrganizationAccessBehavior<TRequest, TResponse>(
    IOrganizationAccessReader accessReader,
    [FromKeyedServices(AuditLogs.Events)] IAuditLog auditLog,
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
            IEventScoped scoped => (await accessReader.ForEventAsync(request.ActorId, scoped.EventId, cancellationToken), scoped.EventId),
            ITicketTypeScoped scoped => (await accessReader.ForTicketTypeAsync(request.ActorId, scoped.TicketTypeId, cancellationToken), scoped.TicketTypeId),
            _ => (null, Guid.Empty)
        };

        if (access is null || request.ActorId == Guid.Empty || !access.Role.Allows(request.RequiredCapability))
        {
            Guid? owner = access?.OrganizationId ?? request switch
            {
                IOrganizationScoped scoped => scoped.OrganizationId,
                IEventScoped scoped => await accessReader.OwnerOfEventAsync(scoped.EventId, cancellationToken),
                ITicketTypeScoped scoped => await accessReader.OwnerOfTicketTypeAsync(scoped.TicketTypeId, cancellationToken),
                _ => null
            };

            await AuditAsync(request, owner, targetId, AuditOutcome.Denied, null, cancellationToken);

            return Evently.Common.Domain.Organizations.OrganizationAccess.Failure<TResponse>(OrganizationErrors.AccessDenied);
        }

        if (access.Status == OrganizationStatus.Suspended && request.RequiredCapability != OrganizationCapability.View)
        {
            await AuditAsync(request, access.OrganizationId, targetId, AuditOutcome.Denied, OrganizationErrors.Suspended.Code, cancellationToken);

            return Evently.Common.Domain.Organizations.OrganizationAccess.Failure<TResponse>(OrganizationErrors.Suspended);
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
        // Reads are not audited (they change nothing and would flood the log).
        if (request is not IBaseCommand)
        {
            return;
        }

        await auditLog.RecordAsync(
            new AuditEntry(organizationId, request.ActorId, AuditAction.Of(request), targetId, outcome, detail, dateTimeProvider.UtcNow),
            cancellationToken);
    }
}
