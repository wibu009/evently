using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Application.Organizations.ApplyStatusChange;

public sealed record ApplyOrganizationStatusChangeCommand(
    Guid OrganizationId,
    OrganizationStatus Status,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyOrganizationStatusChangeCommandHandler(IOrganizationStatusStore statusStore)
    : ICommandHandler<ApplyOrganizationStatusChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationStatusChangeCommand request, CancellationToken cancellationToken)
    {
        await statusStore.ApplyAsync(
            request.OrganizationId,
            request.Status,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
