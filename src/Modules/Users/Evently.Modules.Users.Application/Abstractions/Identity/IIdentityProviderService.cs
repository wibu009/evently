using Evently.Common.Domain;

namespace Evently.Modules.Users.Application.Abstractions.Identity;

public interface IIdentityProviderService
{
    Task<Result<string>> RegisterUserAsync(UserModel user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Grants a realm role at the identity provider (idempotent). The IdP uses it to require
    /// a second factor and to gate the Console client.
    /// </summary>
    Task<Result> AssignRealmRoleAsync(string identityId, string roleName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends every session, makes the current password useless and emails a link for choosing a new one. The value tells
    /// whether that email could be sent; without it "Forgot password" does the same.
    /// </summary>
    Task<Result<bool>> SecureAccountAsync(string identityId, CancellationToken cancellationToken = default);
}
