using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;

namespace Evently.Modules.Events.Application.Events.PublishEvent;

public sealed record PublishAttestationInput(
    string Version,
    string TextSha256,
    string? PermitReference,
    string? ClientIp,
    string? UserAgent);

public sealed record PublishEventCommand(
    Guid ActorId,
    Guid EventId,
    PublishAttestationInput? Attestation = null,
    string? ClientIp = null) : ICommand, IEventScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
