using Evently.Common.Application.EventBus;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.IntegrationEvents.Organizations;

/// <summary>Evently staff verified, suspended or reinstated an organization. Ticketing stops sales while suspended.</summary>
public sealed class OrganizationStatusChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid organizationId,
    OrganizationStatus status)
    : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrganizationId { get; init; } = organizationId;

    public OrganizationStatus Status { get; init; } = status;
}
