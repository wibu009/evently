using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.RemoveMember;

internal sealed class RemoveMemberCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveMemberCommand, MemberChangeResponse>
{
    public async Task<Result<MemberChangeResponse>> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure<MemberChangeResponse>(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result<MemberChange> result = organization.RemoveMember(request.MemberId, request.ActorId, dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return Result.Failure<MemberChangeResponse>(result.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new MemberChangeResponse(result.Value.EffectiveAtUtc);
    }
}
