using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

public sealed class TicketingPaymentsOptions
{
    public const string SectionName = "Ticketing:PaymentsService";

    public string BaseUrl { get; init; } = "http://localhost:5006";

    public string InternalApiKey { get; init; } = "evently-internal-dev-key";

    public bool RequireOrganizerConnection { get; init; }

    /// <summary>The gateway of organizers without their own: <c>fake</c> or <c>stripe</c>, in any letter case.</summary>
    public string DefaultPlatformProvider { get; init; } = FakeProvider;

    public const string FakeProvider = "fake";

    private static readonly string[] PlatformProviders = [FakeProvider, "stripe"];

    /// <summary>The key Payments knows the gateway by, or null when the setting names no platform gateway (refused at startup).</summary>
    public string? PlatformProviderKey =>
        Array.Find(PlatformProviders, key => string.Equals(key, DefaultPlatformProvider?.Trim(), StringComparison.OrdinalIgnoreCase));
}

public enum CancelPaymentOutcome
{
    Canceled = 0,
    AlreadyPaid = 1,
    StillProcessing = 2,
    NotFound = 3
}

public interface IPaymentsServiceClient
{
    Task<Result<Guid>> CreatePaymentAsync(
        Guid orderId,
        Guid organizationId,
        Guid customerId,
        decimal amount,
        string currency,
        string? provider,
        Guid? paymentConnectionId,
        decimal? platformFeeCollected,
        DateTime? paymentDueUtc,
        CancellationToken cancellationToken = default);

    Task<Result<CancelPaymentOutcome>> CancelPaymentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default);

    /// <summary>Has Payments return <paramref name="amount"/>. Asking again with the same <paramref name="refundId"/> refunds once.</summary>
    Task<Result> RefundOrderPaymentAsync(
        Guid orderId,
        string? reason,
        Guid refundId,
        decimal amount,
        CancellationToken cancellationToken = default);
}
