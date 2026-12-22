using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.SyncReplicas;

public sealed record ApplyOrganizationStatusChangeCommand(
    Guid OrganizationId,
    OrganizationStatus Status,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyOrganizationStatusChangeCommandHandler(IOrganizationReplicaStore replicaStore)
    : ICommandHandler<ApplyOrganizationStatusChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationStatusChangeCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.UpdateStatusAsync(
            request.OrganizationId,
            request.Status,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
