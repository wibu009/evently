using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Abstractions.Organizations;

namespace Evently.Modules.Attendance.Application.Organizations.ApplyMembershipChange;

internal sealed class ApplyMembershipChangeCommandHandler(IOrganizationMembershipStore store)
    : ICommandHandler<ApplyMembershipChangeCommand>
{
    public async Task<Result> Handle(ApplyMembershipChangeCommand request, CancellationToken cancellationToken)
    {
        await store.ApplyAsync(
            request.OrganizationId,
            request.UserId,
            request.Role,
            request.IsMember,
            request.ChangedAtUtc,
            cancellationToken);

        return Result.Success();
    }
}
