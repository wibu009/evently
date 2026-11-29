using Evently.Common.Domain;

namespace Evently.Modules.Users.Domain.Users;

public static class UserErrors
{
    public static Error NotFound(Guid userId) => Error.NotFound("Users.NotFound", $"User with id {userId} not found");
    public static Error NotFound(string identityId) => Error.NotFound("Users.NotFound", $"User with IDP id {identityId} not found");
    public static Error NotFoundByEmail(string email) => Error.NotFound("Users.NotFoundByEmail", $"User with email {email} not found");
    public static Error RoleNotFound(List<string> roles) => Error.NotFound("Users.RoleNotFound", $"Roles {string.Join(", ", roles)} not found");

    public static readonly Error EmailAlreadyBound = Error.Conflict(
        "Users.EmailAlreadyBound",
        "This email already belongs to another account");
}
