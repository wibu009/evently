using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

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

public sealed class PaymentConnectionVerifiedDomainEvent(Guid connectionId, Guid organizationId) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;
}

public sealed class PaymentConnectionAwaitingSellerDomainEvent(Guid connectionId, Guid organizationId) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;
}

public sealed class PaymentConnectionDisabledDomainEvent(Guid connectionId, Guid organizationId) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;
}

/// <summary>What the owners of the organization are told about.</summary>
public enum PaymentConnectionAlert
{
    Connected = 0,
    KeysReplaced = 1,
    Disabled = 2
}

public sealed class PaymentConnectionAlertDomainEvent(Guid connectionId, Guid organizationId, PaymentConnectionAlert alert) : DomainEvent
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;

    public PaymentConnectionAlert Alert { get; init; } = alert;
}
