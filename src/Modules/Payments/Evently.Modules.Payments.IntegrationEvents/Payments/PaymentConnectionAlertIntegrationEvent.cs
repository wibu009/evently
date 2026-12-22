using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

/// <summary>Where the ticket money of an organization goes, or the keys used for it, changed: its owners must hear about it.</summary>
public sealed class PaymentConnectionAlertIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid organizationId,
    int alert,
    string displayLabel,
    DateTime? activeFromUtc) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid OrganizationId { get; init; } = organizationId;

    /// <summary>0 = connected, 1 = keys replaced, 2 = disabled.</summary>
    public int Alert { get; init; } = alert;

    public string DisplayLabel { get; init; } = displayLabel;

    public DateTime? ActiveFromUtc { get; init; } = activeFromUtc;
}
