using Evently.Common.Application.Messaging;

namespace Evently.Modules.Users.Application.Users.RegisterUser;

/// <param name="EmailVerified">
/// Only trusted callers (the development seeder) may pass true. Public sign-ups start unverified and
/// prove the address through the identity provider's verification email.
/// </param>
/// <param name="OtpSecret">
/// Only the development seeder passes this: it enrolls the account's authenticator with a known secret, so an AI
/// agent (or a script) can sign in to the apps that always ask for a second factor. The public endpoint never sets it.
/// </param>
public sealed record RegisterUserCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    bool EmailVerified = false,
    string? OtpSecret = null) : ICommand<Guid>;
