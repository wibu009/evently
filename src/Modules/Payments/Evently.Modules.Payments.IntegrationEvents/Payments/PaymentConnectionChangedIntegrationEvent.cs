using Evently.Common.Application.EventBus;

namespace Evently.Modules.Payments.IntegrationEvents.Payments;

public sealed class PaymentConnectionChangedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid connectionId,
    Guid organizationId,
    string provider,
    int mode,
    int status,
    string supportedCurrencies,
    bool splitsPlatformFee,
    DateTime? activeFromUtc) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid ConnectionId { get; init; } = connectionId;

    public Guid OrganizationId { get; init; } = organizationId;

    public string Provider { get; init; } = provider;

    public int Mode { get; init; } = mode;

    public int Status { get; init; } = status;

    public string SupportedCurrencies { get; init; } = supportedCurrencies;

    public bool SplitsPlatformFee { get; init; } = splitsPlatformFee;

    /// <summary>New orders may use the connection from this moment on. Null: not usable yet.</summary>
    public DateTime? ActiveFromUtc { get; init; } = activeFromUtc;
}
