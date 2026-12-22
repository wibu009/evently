using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.CreateOrganization;

internal sealed class CreateOrganizationCommandHandler(
    IOrganizationRepository organizationRepository,
    IBlockedIdentityRepository blockedIdentityRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOrganizationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        if (await blockedIdentityRepository.IsBlockedAsync(BlockedIdentityKind.OwnerUserId, request.ActorId.ToString(), cancellationToken) ||
            (!string.IsNullOrWhiteSpace(request.ActorEmail) &&
             await blockedIdentityRepository.IsBlockedAsync(BlockedIdentityKind.BillingEmail, request.ActorEmail, cancellationToken)))
        {
            return Result.Failure<Guid>(OrganizationErrors.IdentityBlocked);
        }

        if (await organizationRepository.SlugExistsAsync(request.Slug.Trim().ToLowerInvariant(), cancellationToken))
        {
            return Result.Failure<Guid>(OrganizationErrors.SlugTaken);
        }

        Result<Organization> organization = Organization.Create(
            request.Name,
            request.Slug,
            request.ActorId,
            request.ActorEmail,
            dateTimeProvider.UtcNow);

        if (organization.IsFailure)
        {
            return Result.Failure<Guid>(organization.Error);
        }

        organizationRepository.Insert(organization.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return organization.Value.Id;
    }
}
