using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Payments;

public sealed class PaymentConnectionCreatedDomainEvent(
    Guid connectionId,
    Guid organizationId,
    string provider,
    string mode) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Provider { get; init; } = provider;

    public string Mode { get; init; } = mode;
}

public sealed class PaymentConnectionRotatedDomainEvent(
    Guid connectionId,
    Guid organizationId,
    string provider,
    int keyVersion) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Provider { get; init; } = provider;

    public int KeyVersion { get; init; } = keyVersion;
}

public sealed class PaymentConnectionDegradedDomainEvent(
    Guid connectionId,
    Guid organizationId,
    string provider,
    string reason) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Provider { get; init; } = provider;

    public string Reason { get; init; } = reason;
}
