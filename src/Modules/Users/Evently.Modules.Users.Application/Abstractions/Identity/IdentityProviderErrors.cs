using Evently.Common.Domain;

namespace Evently.Modules.Users.Application.Abstractions.Identity;

public static class IdentityProviderErrors
{
    public static readonly Error EmailIsNotUnique = Error.Conflict("IdentityProvider.EmailIsNotUnique", "Email is not unique");

    public static readonly Error AccountNotSecured = Error.Problem(
        "IdentityProvider.AccountNotSecured",
        "Your account could not be locked. Try again, or use \"Forgot password\" on the sign-in page");

    public static Error RoleAssignmentFailed(string roleName) =>
        Error.Problem("IdentityProvider.RoleAssignmentFailed", $"The identity provider could not assign the '{roleName}' role");
}
