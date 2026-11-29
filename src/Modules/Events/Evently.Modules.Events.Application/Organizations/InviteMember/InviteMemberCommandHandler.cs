using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.InviteMember;

internal sealed class InviteMemberCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<InviteMemberCommand, Guid>
{
    public async Task<Result<Guid>> Handle(InviteMemberCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure<Guid>(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result<OrganizationMember> member = organization.Invite(request.Email, request.Role, dateTimeProvider.UtcNow);
        if (member.IsFailure)
        {
            return Result.Failure<Guid>(member.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return member.Value.Id;
    }
}
