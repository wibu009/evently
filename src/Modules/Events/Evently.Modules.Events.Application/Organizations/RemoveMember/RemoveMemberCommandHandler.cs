using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.RemoveMember;

internal sealed class RemoveMemberCommandHandler(IOrganizationRepository organizationRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveMemberCommand>
{
    public async Task<Result> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result result = organization.RemoveMember(request.MemberId);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
