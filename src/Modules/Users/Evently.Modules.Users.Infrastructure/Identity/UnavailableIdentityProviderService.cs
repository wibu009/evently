using Evently.Common.Domain;
using Evently.Modules.Users.Application.Abstractions.Identity;

namespace Evently.Modules.Users.Infrastructure.Identity;

/// <summary>
/// The Console host has no credential of the marketplace realm. Creating accounts or granting roles there is refused, so
/// taking over the staff host does not give control of the marketplace's identities.
/// </summary>
internal sealed class UnavailableIdentityProviderService : IIdentityProviderService
{
    private static readonly Error Unavailable = Error.Problem(
        "Identity.Unavailable",
        "Marketplace accounts cannot be changed from the staff host");

    public Task<Result<string>> RegisterUserAsync(UserModel user, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure<string>(Unavailable));

    public Task<Result> AssignRealmRoleAsync(string identityId, string roleName, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure(Unavailable));

    public Task<Result<bool>> SecureAccountAsync(string identityId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Failure<bool>(Unavailable));
}
