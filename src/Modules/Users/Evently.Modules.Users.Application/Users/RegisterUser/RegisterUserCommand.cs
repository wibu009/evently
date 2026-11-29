using Evently.Common.Application.Messaging;

namespace Evently.Modules.Users.Application.Users.RegisterUser;

/// <param name="EmailVerified">
/// Only trusted callers (the development seeder) may pass true. Public sign-ups start unverified and
/// prove the address through the identity provider's verification email.
/// </param>
public sealed record RegisterUserCommand(string Email, string Password, string FirstName, string LastName, bool EmailVerified = false) : ICommand<Guid>;
