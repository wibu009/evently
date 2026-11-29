namespace Evently.Common.Application.Authentication;

public interface ICurrentActor
{
    Guid Id { get; }
    string IdentityId { get; }

    /// <summary>The caller's email, only when the identity provider marked it verified; otherwise null.</summary>
    string? VerifiedEmail { get; }
}
