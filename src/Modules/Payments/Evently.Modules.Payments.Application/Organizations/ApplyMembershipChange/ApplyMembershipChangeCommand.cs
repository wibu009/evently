using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Application.Organizations.ApplyMembershipChange;

public sealed record ApplyMembershipChangeCommand(
    Guid OrganizationId,
    Guid UserId,
    OrganizationRole Role,
    bool IsMember,
    DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplyMembershipChangeCommandHandler(IOrganizationMembershipStore membershipStore)
    : ICommandHandler<ApplyMembershipChangeCommand>
{
    public async Task<Result> Handle(ApplyMembershipChangeCommand request, CancellationToken cancellationToken)
    {
        await membershipStore.ApplyAsync(
            request.OrganizationId,
            request.UserId,
            request.Role,
            request.IsMember,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
