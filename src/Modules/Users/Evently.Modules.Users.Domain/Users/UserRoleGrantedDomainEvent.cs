using Evently.Common.Domain;

namespace Evently.Modules.Users.Domain.Users;

public sealed class UserRoleGrantedDomainEvent(Guid userId, string roleName) : DomainEvent
{
    public Guid UserId { get; init; } = userId;

    public string RoleName { get; init; } = roleName;
}
