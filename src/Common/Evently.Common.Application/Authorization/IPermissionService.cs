using Evently.Common.Domain;

namespace Evently.Common.Application.Authorization;

/// <summary>
/// Who the access token says the caller is. Accounts created on the identity provider's sign-up page
/// are provisioned from these claims the first time they call the API.
/// </summary>
public sealed record IdentityClaims(string IdentityId, string? Email, string? FirstName, string? LastName);

public interface IPermissionService
{
    Task<Result<PermissionsResponse>> GetUserPermissionsAsync(IdentityClaims identity);
}
