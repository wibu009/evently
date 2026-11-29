using Evently.Common.Domain;

namespace Evently.Modules.Users.Application.Abstractions.Identity;

public static class IdentityProviderErrors
{
    public static readonly Error EmailIsNotUnique = Error.Conflict("IdentityProvider.EmailIsNotUnique", "Email is not unique");

    public static Error RoleAssignmentFailed(string roleName) =>
        Error.Problem("IdentityProvider.RoleAssignmentFailed", $"The identity provider could not assign the '{roleName}' role");
}
