using System.Net;
using Evently.Common.Domain;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Users.Infrastructure.Identity;

internal sealed class IdentityProviderService(
    KeyCloakClient keyCloakClient,
    ILogger<IdentityProviderService> logger)
    : IIdentityProviderService
{
    private const string PasswordCredentialType = "Password";
    
    // POST/ /admin/realms/{realm}/users
    public async Task<Result<string>> RegisterUserAsync(UserModel user, CancellationToken cancellationToken = default)
    {
        var userRepresentation = new UserRepresentation(
            user.Email,
            user.Email,
            user.FirstName,
            user.LastName,
            user.EmailVerified,
            true,
            [new CredentialRepresentation(PasswordCredentialType, user.Password, false)],
            // Unverified addresses must be proven before they can receive tickets or invitations.
            user.EmailVerified ? null : ["VERIFY_EMAIL"]);

        try
        {
            string identityId = await keyCloakClient.RegisterUserAsync(userRepresentation, cancellationToken);
            
            return identityId;
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Conflict)
        {
            logger.LogError(exception, "User registration failed");
            return Result.Failure<string>(IdentityProviderErrors.EmailIsNotUnique);
        }
    }

    public async Task<Result> AssignRealmRoleAsync(string identityId, string roleName, CancellationToken cancellationToken = default)
    {
        try
        {
            await keyCloakClient.AssignRealmRoleAsync(identityId, roleName, cancellationToken);

            return Result.Success();
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogError(exception, "Realm role {Role} or identity {IdentityId} not found", roleName, identityId);

            return Result.Failure(IdentityProviderErrors.RoleAssignmentFailed(roleName));
        }
    }
}
