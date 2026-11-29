using Evently.Common.Application.Authorization;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Users.GetUserPermissions;
using Evently.Modules.Users.Application.Users.ProvisionUser;
using MediatR;

namespace Evently.Modules.Users.Infrastructure.Authorization;

internal sealed class PermissionService(ISender sender) : IPermissionService
{
    public async Task<Result<PermissionsResponse>> GetUserPermissionsAsync(IdentityClaims identity)
    {
        Result<PermissionsResponse> result = await sender.Send(new GetUserPermissionsQuery(identity.IdentityId));
        if (result.IsSuccess || string.IsNullOrWhiteSpace(identity.Email))
        {
            return result;
        }

        // Signed up on the identity provider's page: create the account on first use.
        Result provisioned = await sender.Send(new ProvisionUserCommand(
            identity.IdentityId,
            identity.Email,
            identity.FirstName ?? string.Empty,
            identity.LastName ?? string.Empty));

        return provisioned.IsFailure
            ? Result.Failure<PermissionsResponse>(provisioned.Error)
            : await sender.Send(new GetUserPermissionsQuery(identity.IdentityId));
    }
}
