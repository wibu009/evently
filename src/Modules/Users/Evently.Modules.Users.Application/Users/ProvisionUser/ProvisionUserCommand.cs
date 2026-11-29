using Evently.Common.Application.Messaging;

namespace Evently.Modules.Users.Application.Users.ProvisionUser;

/// <summary>Creates the local account of an identity that signed up on the identity provider (idempotent).</summary>
public sealed record ProvisionUserCommand(string IdentityId, string Email, string FirstName, string LastName) : ICommand;
