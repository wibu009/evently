using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.CancelOwnerExit;

/// <summary>Stops the scheduled removal or demotion of an owner.</summary>
public sealed record CancelOwnerExitCommand(Guid ActorId, Guid OrganizationId, Guid MemberId) : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

internal sealed class CancelOwnerExitCommandHandler(IOrganizationRepository organizationRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<CancelOwnerExitCommand>
{
    public async Task<Result> Handle(CancelOwnerExitCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result result = organization.CancelOwnerExit(request.MemberId, request.ActorId);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
