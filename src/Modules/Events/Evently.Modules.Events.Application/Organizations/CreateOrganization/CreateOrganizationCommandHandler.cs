using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Domain.Organizations;

namespace Evently.Modules.Events.Application.Organizations.CreateOrganization;

internal sealed class CreateOrganizationCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<CreateOrganizationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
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
