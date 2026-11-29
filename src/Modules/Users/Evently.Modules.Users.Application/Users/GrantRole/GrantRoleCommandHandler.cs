using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Abstractions.Data;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Evently.Modules.Users.Domain.Users;

namespace Evently.Modules.Users.Application.Users.GrantRole;

internal sealed class GrantRoleCommandHandler(
    IUserRepository userRepository,
    IIdentityProviderService identityProviderService,
    IUnitOfWork unitOfWork)
    : ICommandHandler<GrantRoleCommand>
{
    public async Task<Result> Handle(GrantRoleCommand request, CancellationToken cancellationToken)
    {
        var role = Role.FromName(request.RoleName);
        if (role is null)
        {
            return Result.Failure(UserErrors.RoleNotFound([request.RoleName]));
        }

        User? user = await userRepository.GetByEmailWithRolesAsync(request.Email, cancellationToken);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFoundByEmail(request.Email));
        }

        // The IdP first: a retry after a failed save simply re-applies an idempotent mapping.
        Result assigned = await identityProviderService.AssignRealmRoleAsync(
            user.IdentityId,
            role.Name.ToLowerInvariant(),
            cancellationToken);

        if (assigned.IsFailure)
        {
            return assigned;
        }

        // Already granted: the role instance is tracked through the user's roles, so attaching the
        // static one again would conflict. Granting twice is a no-op.
        if (user.Roles.Any(r => r.Name == role.Name))
        {
            return Result.Success();
        }

        userRepository.AttachRole(role);

        if (user.GrantRole(role))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
