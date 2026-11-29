using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.Application.Abstractions.Organizations;

/// <summary>Tenant isolation for every organizer request of the Ticketing module; organizer commands are audited.</summary>
public sealed class OrganizationAccessBehavior<TRequest, TResponse>(
    IOrganizationAccessReader accessReader,
    [FromKeyedServices(AuditLogs.Ticketing)] IAuditLog auditLog,
    IDateTimeProvider dateTimeProvider)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IOrganizationRequest
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        (OrganizationRoleGrant? grant, Guid targetId) = request switch
        {
            IOrganizationScoped scoped => (await accessReader.ForOrganizationAsync(request.ActorId, scoped.OrganizationId, cancellationToken), scoped.OrganizationId),
            IEventScoped scoped => (await accessReader.ForEventAsync(request.ActorId, scoped.EventId, cancellationToken), scoped.EventId),
            IPromoCodeScoped scoped => (await accessReader.ForPromoCodeAsync(request.ActorId, scoped.PromoCodeId, cancellationToken), scoped.PromoCodeId),
            IPaymentScoped scoped => (await accessReader.ForPaymentAsync(request.ActorId, scoped.PaymentId, cancellationToken), scoped.PaymentId),
            _ => (null, Guid.Empty)
        };

        if (!OrganizationAccess.Grants(grant?.Role, request.ActorId, request.RequiredCapability))
        {
            Guid? owner = grant?.OrganizationId ?? await accessReader.OwnerOfAsync(request, cancellationToken);

            await AuditAsync(request, owner, targetId, AuditOutcome.Denied, null, cancellationToken);

            return OrganizationAccess.Failure<TResponse>(OrganizationAccess.Denied);
        }

        TResponse response = await next(cancellationToken);

        await AuditAsync(
            request,
            grant!.OrganizationId,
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
