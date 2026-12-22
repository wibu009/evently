using Evently.Common.Application.Messaging;

namespace Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;

/// <summary>
/// Binds every pending invitation addressed to the caller's verified email. Called when someone opens
/// Studio; an unverified email accepts nothing.
/// </summary>
public sealed record AcceptInvitationsCommand(Guid ActorId, string? VerifiedEmail) : ICommand<int>;
