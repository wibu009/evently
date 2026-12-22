namespace Evently.Modules.Users.Application.Abstractions.Identity;

/// <param name="OtpSecret">A ready-made authenticator secret (development seeding only); null for real sign-ups.</param>
public sealed record UserModel(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    bool EmailVerified = false,
    string? OtpSecret = null);