using System.Collections.Concurrent;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;

namespace Evently.Modules.Ticketing.IntegrationTests.Abstractions;

internal sealed class FakePaymentsServiceClient : IPaymentsServiceClient
{
    private readonly ConcurrentDictionary<Guid, FakePaymentEntry> _byOrderId = new();

    public Task<Result<Guid>> CreatePaymentAsync(
        Guid orderId,
        Guid organizationId,
        Guid customerId,
        decimal amount,
        string currency,
        string? provider,
        Guid? paymentConnectionId,
        decimal? platformFeeCollected,
        DateTime? paymentDueUtc,
        CancellationToken cancellationToken = default)
    {
        FakePaymentEntry entry = _byOrderId.GetOrAdd(
            orderId,
            key => new FakePaymentEntry(
                Guid.CreateVersion7(),
                key,
                organizationId,
                customerId,
                amount,
                currency,
                provider ?? "fake",
                paymentConnectionId,
                platformFeeCollected));

        return Task.FromResult(Result.Success(entry.PaymentId));
    }

    public Task<Result<CancelPaymentOutcome>> CancelPaymentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        if (!_byOrderId.TryGetValue(orderId, out FakePaymentEntry? entry))
        {
            return Task.FromResult(Result.Success(CancelPaymentOutcome.NotFound));
        }

        if (entry.Status == PaymentStatus.Succeeded)
        {
            return Task.FromResult(Result.Success(CancelPaymentOutcome.AlreadyPaid));
        }

        entry.Status = PaymentStatus.Canceled;
        return Task.FromResult(Result.Success(CancelPaymentOutcome.Canceled));
    }

    public Task<Result> RefundOrderPaymentAsync(
        Guid orderId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        if (!_byOrderId.TryGetValue(orderId, out FakePaymentEntry? entry))
        {
            return Task.FromResult(Result.Failure(PaymentErrors.NotFound(orderId)));
        }

        entry.RefundCount++;
        entry.LastRefundReason = reason;
        return Task.FromResult(Result.Success());
    }

    public FakePaymentEntry? GetByOrderId(Guid orderId) =>
        _byOrderId.TryGetValue(orderId, out FakePaymentEntry? entry) ? entry : null;

    public void MarkSucceeded(Guid orderId)
    {
        if (_byOrderId.TryGetValue(orderId, out FakePaymentEntry? entry))
        {
            entry.Status = PaymentStatus.Succeeded;
        }
    }

    public void MarkFailed(Guid orderId)
    {
        if (_byOrderId.TryGetValue(orderId, out FakePaymentEntry? entry))
        {
            entry.Status = PaymentStatus.Failed;
        }
    }

    public void Clear() => _byOrderId.Clear();

    internal sealed class FakePaymentEntry(
        Guid paymentId,
        Guid orderId,
        Guid organizationId,
        Guid customerId,
        decimal amount,
        string currency,
        string provider,
        Guid? paymentConnectionId,
        decimal? platformFeeCollected)
    {
        public Guid PaymentId { get; } = paymentId;
        public Guid OrderId { get; } = orderId;
        public Guid OrganizationId { get; } = organizationId;
        public Guid CustomerId { get; } = customerId;
        public decimal Amount { get; } = amount;
        public string Currency { get; } = currency;
        public string Provider { get; } = provider;
        public Guid? PaymentConnectionId { get; } = paymentConnectionId;
        public decimal? PlatformFeeCollected { get; } = platformFeeCollected;
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public int RefundCount { get; set; }
        public string? LastRefundReason { get; set; }
    }
}
