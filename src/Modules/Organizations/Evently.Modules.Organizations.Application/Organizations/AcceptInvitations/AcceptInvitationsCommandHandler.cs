using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;

internal sealed class AcceptInvitationsCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<AcceptInvitationsCommand, int>
{
    public async Task<Result<int>> Handle(AcceptInvitationsCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.VerifiedEmail) || request.ActorId == Guid.Empty)
        {
            return 0;
        }

        IReadOnlyList<Organization> organizations =
            await organizationRepository.GetWithPendingInvitationAsync(request.VerifiedEmail.Trim().ToLowerInvariant(), cancellationToken);

        int accepted = organizations.Count(o => o.AcceptInvitation(request.ActorId, request.VerifiedEmail, dateTimeProvider.UtcNow));

        if (accepted > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return accepted;
    }
}
