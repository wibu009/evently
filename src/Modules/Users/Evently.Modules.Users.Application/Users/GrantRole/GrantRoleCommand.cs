using Evently.Common.Application.Messaging;

namespace Evently.Modules.Users.Application.Users.GrantRole;

/// <summary>Grants an Evently role, keeping the identity provider's realm role in step.</summary>
public sealed record GrantRoleCommand(string Email, string RoleName) : ICommand;
