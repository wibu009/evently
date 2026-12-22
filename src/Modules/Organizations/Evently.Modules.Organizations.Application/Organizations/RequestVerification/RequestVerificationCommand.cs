using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;

namespace Evently.Modules.Organizations.Application.Organizations.RequestVerification;

/// <summary>An owner asks Evently staff to verify the organization (lifts the sales limits).</summary>
public sealed record RequestVerificationCommand(Guid ActorId, Guid OrganizationId, string? Note) : ICommand, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageMembers;
}

internal sealed class RequestVerificationCommandHandler(
    IOrganizationRepository organizationRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RequestVerificationCommand>
{
    public async Task<Result> Handle(RequestVerificationCommand request, CancellationToken cancellationToken)
    {
        Organization? organization = await organizationRepository.GetAsync(request.OrganizationId, cancellationToken);
        if (organization is null)
        {
            return Result.Failure(OrganizationErrors.NotFound(request.OrganizationId));
        }

        Result requested = organization.RequestVerification(request.Note, dateTimeProvider.UtcNow);
        if (requested.IsFailure)
        {
            return requested;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
