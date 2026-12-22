using System.Net;
using System.Text.Json;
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
    private const string OtpCredentialType = "otp";

    // Matches the realm's default one-time-password policy (TOTP, HMAC-SHA1, 6 digits, 30 seconds).
    private const string TotpCredentialData = "{\"subType\":\"totp\",\"digits\":6,\"counter\":0,\"period\":30,\"algorithm\":\"HmacSHA1\"}";
    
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
            BuildCredentials(user),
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

    private static CredentialRepresentation[] BuildCredentials(UserModel user)
    {
        var password = new CredentialRepresentation(PasswordCredentialType, user.Password, false);
        if (string.IsNullOrWhiteSpace(user.OtpSecret))
        {
            return [password];
        }

        // Keycloak takes the TOTP key from the UTF-8 bytes of the stored secret text.
        var otp = new CredentialRepresentation(
            OtpCredentialType,
            SecretData: JsonSerializer.Serialize(new { value = user.OtpSecret }),
            CredentialData: TotpCredentialData);

        return [password, otp];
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

    public async Task<Result<bool>> SecureAccountAsync(string identityId, CancellationToken cancellationToken = default)
    {
        try
        {
            // The password first: a session ended before that could simply be opened again.
            await keyCloakClient.DeletePasswordsAsync(identityId, cancellationToken);
            await keyCloakClient.EndSessionsAsync(identityId, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "The account of identity {IdentityId} could not be secured", identityId);

            return Result.Failure<bool>(IdentityProviderErrors.AccountNotSecured);
        }

        try
        {
            await keyCloakClient.SendNewPasswordEmailAsync(identityId, cancellationToken);

            return true;
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "The new-password email for identity {IdentityId} could not be sent", identityId);

            return false;
        }
    }
}
