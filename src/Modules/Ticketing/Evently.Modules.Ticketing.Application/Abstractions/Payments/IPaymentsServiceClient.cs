using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Application.Abstractions.Payments;

public sealed class TicketingPaymentsOptions
{
    public const string SectionName = "Ticketing:PaymentsService";

    public string BaseUrl { get; init; } = "http://localhost:5006";

    public string InternalApiKey { get; init; } = "evently-internal-dev-key";

    public bool RequireOrganizerConnection { get; init; }

    public string DefaultPlatformProvider { get; init; } = "fake";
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

    Task<Result> RefundOrderPaymentAsync(
        Guid orderId,
        string? reason = null,
        CancellationToken cancellationToken = default);
}
