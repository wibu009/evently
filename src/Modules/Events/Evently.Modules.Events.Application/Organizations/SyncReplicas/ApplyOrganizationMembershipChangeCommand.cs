using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.SyncReplicas;

public sealed record ApplyOrganizationMembershipChangeCommand(
    Guid OrganizationId,
    Guid UserId,
    OrganizationRole Role,
    bool IsMember,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyOrganizationMembershipChangeCommandHandler(IOrganizationReplicaStore replicaStore)
    : ICommandHandler<ApplyOrganizationMembershipChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationMembershipChangeCommand request, CancellationToken cancellationToken)
    {
        await replicaStore.UpsertMembershipAsync(
            request.OrganizationId,
            request.UserId,
            request.Role,
            request.IsMember,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
