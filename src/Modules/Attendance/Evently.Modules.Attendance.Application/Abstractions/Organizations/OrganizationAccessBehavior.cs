using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using MediatR;

namespace Evently.Modules.Attendance.Application.Abstractions.Organizations;

/// <summary>Tenant isolation for door and dashboard requests of the Attendance module.</summary>
public sealed class OrganizationAccessBehavior<TRequest, TResponse>(IOrganizationAccessReader accessReader)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IEventScoped
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        OrganizationRole? role = await accessReader.ForEventAsync(request.ActorId, request.EventId, cancellationToken);

        return OrganizationAccess.Grants(role, request.ActorId, request.RequiredCapability)
            ? await next(cancellationToken)
            : OrganizationAccess.Failure<TResponse>(OrganizationAccess.Denied);
    }
}
