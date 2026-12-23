#pragma warning disable CA1054, CA1056 // Hosted checkout URLs are EF-mapped validated strings by design.

using Evently.Common.Domain;
using Evently.Common.Domain.Money;

namespace Evently.Modules.Payments.Domain.Payments;

/// <summary>
/// The money side of an order. A payment is created together with the order (amount fixed
/// server-side at checkout) and is completed by the customer through a payment gateway
/// session. The gateway is the source of truth for whether money moved; this aggregate only
/// records verified outcomes.
/// </summary>
public sealed class Payment : Entity
{
    private Payment() { }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid OrganizationId { get; private set; }

    public Guid CustomerId { get; private set; }

    /// <summary>The gateway that holds this payment (e.g. <c>stripe</c>, <c>payos</c>, <c>fake</c>).</summary>
    public string Provider { get; private set; } = string.Empty;

    /// <summary>The organizer's BYOPG connection that owns this payment, or null for platform-level fallback.</summary>
    public Guid? PaymentConnectionId { get; private set; }

    /// <summary>The gateway's id for this payment (e.g. a Stripe PaymentIntent id).</summary>
    public string? TransactionReference { get; private set; }

    /// <summary>Optional hosted checkout URL returned by redirect-based gateways (e.g. PayOS).</summary>
    public string? CheckoutUrl { get; private set; }

    /// <summary>Optional VietQR or QR payload returned by QR-based gateways (e.g. PayOS).</summary>
    public string? QrCodeData { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>
    /// Evently's fee split off by the gateway at payment time (Stripe Connect application fee), quoted when the
    /// order was placed. Null when the gateway does not split fees (the fee is then billed to the seller).
    /// </summary>
    public decimal? PlatformFeeCollected { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public PaymentStatus Status { get; private set; }

    public decimal? AmountRefunded { get; private set; } = decimal.Zero;

    /// <summary>The most recent decline / failure reason reported by the gateway.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Gateway id of the last declined attempt, so re-reading the same decline is not counted twice.</summary>
    public string? LastFailedAttemptReference { get; private set; }

    /// <summary>Declined attempts so far. A decline never cancels the order: the customer may retry until the deadline.</summary>
    public int FailedAttempts { get; private set; }

    public DateTime? PaymentDueUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? PaidAtUtc { get; private set; }

    public DateTime? CanceledAtUtc { get; private set; }

    public DateTime? RefundedAtUtc { get; private set; }

    /// <summary>A chargeback the buyer opened with their bank, if any.</summary>
    public PaymentDisputeStatus Dispute { get; private set; }

    public bool IsFullyRefunded => AmountRefunded >= Amount;

    public decimal RefundableAmount => Status == PaymentStatus.Succeeded ? Amount - (AmountRefunded ?? decimal.Zero) : decimal.Zero;

    public static Payment Create(
        Guid orderId,
        Guid organizationId,
        Guid customerId,
        decimal amount,
        string currency,
        string provider,
        DateTime utcNow,
        DateTime? paymentDueUtc = null,
        Guid? paymentConnectionId = null,
        decimal? platformFeeCollected = null)
    {
        return new Payment
        {
            Id = Guid.CreateVersion7(),
            OrderId = orderId,
            OrganizationId = organizationId,
            CustomerId = customerId,
            Provider = provider,
            PaymentConnectionId = paymentConnectionId,
            PlatformFeeCollected = platformFeeCollected is > 0 ? Math.Min(platformFeeCollected.Value, amount) : null,
            TransactionReference = null,
            Amount = amount,
            Currency = currency,
            Status = PaymentStatus.Pending,
            PaymentDueUtc = paymentDueUtc,
            CreatedAtUtc = utcNow
        };
    }

    /// <summary>Links the gateway payment session created for this payment.</summary>
    public Result AttachGatewayPayment(
        string provider,
        string transactionReference,
        string? checkoutUrl = null,
        string? qrCodeData = null)
    {
        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(PaymentErrors.NotPending);
        }

        if (!string.Equals(provider, Provider, StringComparison.Ordinal))
        {
            return Result.Failure(PaymentErrors.ProviderMismatch(Provider, provider));
        }

        if (TransactionReference is not null && TransactionReference != transactionReference)
        {
            return Result.Failure(PaymentErrors.GatewayPaymentAlreadyAttached);
        }

        TransactionReference = transactionReference;
        CheckoutUrl ??= checkoutUrl;
        QrCodeData ??= qrCodeData;

        return Result.Success();
    }

    /// <summary>The gateway declined an attempt. The payment stays open for another try.</summary>
    public Result RecordFailedAttempt(string reason, string attemptReference)
    {
        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(PaymentErrors.NotPending);
        }

        if (attemptReference == LastFailedAttemptReference)
        {
            return Result.Success();
        }

        LastFailedAttemptReference = attemptReference;
        FailedAttempts++;
        FailureReason = reason.Length > 500 ? reason[..500] : reason;

        RaiseDomainEvent(new PaymentAttemptFailedDomainEvent(Id, OrderId, FailureReason, FailedAttempts));

        return Result.Success();
    }

    /// <summary>
    /// Records that the gateway captured the money. Also valid for a payment that was canceled
    /// (money arrived after the order closed): the capture must be recorded so it can be refunded.
    /// Idempotent for the same gateway reference.
    /// </summary>
    public Result Succeed(string transactionReference, DateTime utcNow)
    {
        if (Status == PaymentStatus.Succeeded)
        {
            return TransactionReference == transactionReference
                ? Result.Success()
                : Result.Failure(PaymentErrors.GatewayPaymentAlreadyAttached);
        }

        if (Status is not (PaymentStatus.Pending or PaymentStatus.Canceled))
        {
            return Result.Failure(PaymentErrors.NotPending);
        }

        if (TransactionReference is not null && TransactionReference != transactionReference)
        {
            return Result.Failure(PaymentErrors.GatewayPaymentAlreadyAttached);
        }

        bool arrivedLate = Status == PaymentStatus.Canceled;

        TransactionReference = transactionReference;
        Status = PaymentStatus.Succeeded;
        PaidAtUtc = utcNow;
        FailureReason = null;

        RaiseDomainEvent(new PaymentSucceededDomainEvent(
            Id,
            OrderId,
            OrganizationId,
            Provider,
            PaymentConnectionId,
            transactionReference,
            Amount,
            PlatformFeeCollected,
            Currency,
            utcNow,
            arrivedLate));

        return Result.Success();
    }

    /// <summary>The order closed without payment; the gateway session must no longer be payable.</summary>
    public Result Cancel(DateTime utcNow)
    {
        if (Status == PaymentStatus.Canceled)
        {
            return Result.Success();
        }

        if (Status != PaymentStatus.Pending)
        {
            return Result.Failure(PaymentErrors.NotPending);
        }

        Status = PaymentStatus.Canceled;
        CanceledAtUtc = utcNow;

        RaiseDomainEvent(new PaymentCanceledDomainEvent(Id, OrderId, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Refunds part or all of a captured payment. Each refund gets its own id, which the gateway
    /// call uses as its idempotency key: retries of one refund never pay out twice, while two
    /// separate refunds of the same amount stay distinct.
    /// </summary>
    public Result<Guid> Refund(decimal refundAmount, DateTime utcNow, Guid? requestedRefundId = null)
    {
        if (Status != PaymentStatus.Succeeded)
        {
            return Result.Failure<Guid>(PaymentErrors.NotSucceeded);
        }

        if (refundAmount <= decimal.Zero)
        {
            return Result.Failure<Guid>(PaymentErrors.InvalidRefundAmount);
        }

        decimal currentRefunded = AmountRefunded ?? decimal.Zero;
        if (currentRefunded == Amount)
        {
            return Result.Failure<Guid>(PaymentErrors.AlreadyRefunded);
        }

        if (currentRefunded + refundAmount > Amount)
        {
            return Result.Failure<Guid>(PaymentErrors.NotEnoughFunds);
        }

        // The gateway would round 0.5 JPY and our books would disagree with it. Giving back all that is left always works.
        if (currentRefunded + refundAmount != Amount && !Currencies.IsExact(refundAmount, Currency))
        {
            return Result.Failure<Guid>(PaymentErrors.RefundHasTooManyDecimals(Currency));
        }

        Guid refundId = requestedRefundId ?? Guid.CreateVersion7();
        decimal totalRefunded = currentRefunded + refundAmount;
        AmountRefunded = totalRefunded;

        if (Amount == totalRefunded)
        {
            RefundedAtUtc = utcNow;
            RaiseDomainEvent(new PaymentRefundedDomainEvent(
                Id,
                OrderId,
                OrganizationId,
                refundId,
                Provider,
                TransactionReference!,
                Currency,
                refundAmount,
                totalRefunded,
                Amount,
                utcNow,
                PaymentConnectionId,
                PlatformFeeCollected));
        }
        else
        {
            RaiseDomainEvent(new PaymentPartiallyRefundedDomainEvent(
                Id,
                OrderId,
                OrganizationId,
                refundId,
                Provider,
                TransactionReference!,
                Currency,
                refundAmount,
                totalRefunded,
                Amount,
                utcNow,
                PaymentConnectionId,
                PlatformFeeCollected));
        }

        return refundId;
    }

    /// <summary>
    /// Books money that already went back without Evently (the seller's own refund at the gateway, a lost dispute).
    /// Returns what was still open to book: money can only go back once.
    /// </summary>
    public decimal RecordMoneyBack(decimal amount, DateTime utcNow)
    {
        decimal booked = decimal.Min(amount, RefundableAmount);
        if (booked <= decimal.Zero)
        {
            return decimal.Zero;
        }

        AmountRefunded = (AmountRefunded ?? decimal.Zero) + booked;
        if (IsFullyRefunded)
        {
            RefundedAtUtc = utcNow;
        }

        return booked;
    }

    /// <summary>Follows the dispute as the gateway reports it. A decided dispute is not reopened by a late message.</summary>
    public void ApplyDispute(PaymentDisputeStatus status, DateTime utcNow)
    {
        if (Dispute == status || status == PaymentDisputeStatus.None || Dispute == PaymentDisputeStatus.Lost)
        {
            return;
        }

        Dispute = status;
        RaiseDomainEvent(new PaymentDisputeChangedDomainEvent(Id, status, utcNow));
    }
}
