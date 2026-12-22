using Evently.Common.Application.Auditing;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;

internal sealed class ChangeOrganizationStatusCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    [FromKeyedServices(AuditLogs.Organizations)] IAuditLog auditLog,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ChangeOrganizationStatusCommand>
{
    public async Task<Result> Handle(ChangeOrganizationStatusCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        DateTime utcNow = dateTimeProvider.UtcNow;
        Result result = request.Action switch
        {
            OrganizationStatusAction.Verify => organization.Verify(utcNow),
            OrganizationStatusAction.Suspend => organization.Suspend(request.Reason ?? string.Empty, utcNow),
            _ => organization.Reinstate(utcNow)
        };

        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await auditLog.RecordAsync(
            new AuditEntry(organization.Id, request.StaffId, $"Platform.{request.Action}Organization", organization.Id, AuditOutcome.Succeeded, request.Reason, utcNow),
            cancellationToken);

        return Result.Success();
    }
}
