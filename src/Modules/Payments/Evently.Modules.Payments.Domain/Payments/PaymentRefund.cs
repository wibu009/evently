using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

public enum PaymentRefundStatus
{
    /// <summary>Booked, the gateway has not taken it yet (retried on its own).</summary>
    Pending = 0,

    /// <summary>The gateway took the refund: the money goes back to the buyer's payment method.</summary>
    Succeeded = 1,

    /// <summary>The gateway cannot send the money back (bank transfer, closed card, empty balance): the seller pays the buyer.</summary>
    SellerMustPay = 2,

    /// <summary>The seller confirmed having paid the buyer directly.</summary>
    SellerPaid = 3
}

public enum PaymentRefundSource
{
    Evently = 0,

    /// <summary>Made by the seller in the gateway's own dashboard.</summary>
    Provider = 1,

    /// <summary>A lost chargeback: the bank took the money back.</summary>
    Dispute = 2
}

/// <summary>
/// One refund of a payment and where its money is. The payment's own total says how much is owed back; this says whether
/// it has been sent, so a refund that fails at the gateway is never lost: it is retried and, failing that, becomes
/// something the seller must pay and confirm.
/// </summary>
public sealed class PaymentRefund : Entity
{
    public const int MaxGatewayAttempts = 8;
    public const int MaxReminders = 4;
    private const int MaxReasonLength = 300;
    private static readonly TimeSpan FirstRetry = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LongestRetry = TimeSpan.FromHours(24);
    private static readonly TimeSpan ReminderInterval = TimeSpan.FromDays(7);

    private PaymentRefund()
    {
    }

    /// <summary>Also the gateway's idempotency key.</summary>
    public Guid Id { get; private set; }

    public Guid PaymentId { get; private set; }

    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = string.Empty;

    public PaymentRefundSource Source { get; private set; }

    public PaymentRefundStatus Status { get; private set; }

    public string? ProviderReference { get; private set; }

    public string? FailureReason { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>Next gateway attempt while pending; next reminder while the seller must pay.</summary>
    public DateTime? NextActionAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? CompletedAtUtc { get; private set; }

    public static PaymentRefund Request(Guid id, Payment payment, decimal amount, DateTime utcNow) => new()
    {
        Id = id,
        PaymentId = payment.Id,
        Amount = amount,
        Currency = payment.Currency,
        Source = PaymentRefundSource.Evently,
        Status = PaymentRefundStatus.Pending,
        CreatedAtUtc = utcNow,
        // The outbox makes the first attempt; the job only picks it up when that never happened.
        NextActionAtUtc = utcNow + FirstRetry
    };

    /// <summary>Money that already left the seller without Evently: nothing is sent, only booked.</summary>
    public static PaymentRefund AlreadySent(
        Payment payment,
        decimal amount,
        PaymentRefundSource source,
        string providerReference,
        DateTime utcNow)
    {
        var refund = new PaymentRefund
        {
            Id = Guid.CreateVersion7(),
            PaymentId = payment.Id,
            Amount = amount,
            Currency = payment.Currency,
            Source = source,
            Status = PaymentRefundStatus.Pending,
            CreatedAtUtc = utcNow
        };

        refund.Succeed(providerReference, utcNow);

        return refund;
    }

    public void Succeed(string? providerReference, DateTime utcNow)
    {
        if (Status is PaymentRefundStatus.Succeeded or PaymentRefundStatus.SellerPaid)
        {
            return;
        }

        ProviderReference = providerReference ?? ProviderReference;
        FailureReason = null;
        Complete(PaymentRefundStatus.Succeeded, utcNow);
    }

    /// <summary>
    /// The gateway did not take the refund this time. It is tried again with growing pauses (a bit over two days in all), then
    /// handed to the seller so the buyer is not left waiting.
    /// </summary>
    public void RecordFailedAttempt(string reason, DateTime utcNow)
    {
        if (Status != PaymentRefundStatus.Pending)
        {
            return;
        }

        Attempts++;
        if (Attempts >= MaxGatewayAttempts)
        {
            HandToSeller(reason, utcNow);
            return;
        }

        FailureReason = Shorten(reason);
        double minutes = FirstRetry.TotalMinutes * Math.Pow(3, Attempts - 1);
        NextActionAtUtc = utcNow + TimeSpan.FromMinutes(Math.Min(minutes, LongestRetry.TotalMinutes));
    }

    /// <summary>Waits without using up an attempt, for example while the buyer's bank decides on a dispute.</summary>
    public void Postpone(string reason, DateTime utcNow)
    {
        if (Status == PaymentRefundStatus.Pending)
        {
            FailureReason = Shorten(reason);
            NextActionAtUtc = utcNow + LongestRetry;
        }
    }

    /// <summary>The gateway cannot pay the buyer, or a refund it took came back (closed card).</summary>
    public void HandToSeller(string reason, DateTime utcNow)
    {
        if (Status is PaymentRefundStatus.SellerMustPay or PaymentRefundStatus.SellerPaid)
        {
            return;
        }

        FailureReason = Shorten(reason);
        Attempts = 0;
        CompletedAtUtc = null;
        NextActionAtUtc = utcNow + ReminderInterval;
        ChangeStatus(PaymentRefundStatus.SellerMustPay, utcNow);
    }

    public Result ConfirmPaidBySeller(DateTime utcNow)
    {
        if (Status == PaymentRefundStatus.SellerPaid)
        {
            return Result.Success();
        }

        if (Status != PaymentRefundStatus.SellerMustPay)
        {
            return Result.Failure(PaymentErrors.RefundNotOwedBySeller);
        }

        Complete(PaymentRefundStatus.SellerPaid, utcNow);

        return Result.Success();
    }

    /// <summary>Counts a reminder to the seller; reminders stop after <see cref="MaxReminders"/>, the debt does not.</summary>
    public void RecordReminder(DateTime utcNow)
    {
        if (Status != PaymentRefundStatus.SellerMustPay)
        {
            return;
        }

        Attempts++;
        NextActionAtUtc = Attempts >= MaxReminders ? null : utcNow + ReminderInterval;
    }

    private void Complete(PaymentRefundStatus status, DateTime utcNow)
    {
        NextActionAtUtc = null;
        CompletedAtUtc = utcNow;
        ChangeStatus(status, utcNow);
    }

    private void ChangeStatus(PaymentRefundStatus status, DateTime utcNow)
    {
        bool booked = Status == PaymentRefundStatus.Pending;
        Status = status;

        RaiseDomainEvent(booked
            ? new PaymentRefundBookedDomainEvent(Id, utcNow)
            : new PaymentRefundStatusChangedDomainEvent(Id, status, utcNow));
    }

    private static string Shorten(string reason) => reason.Length <= MaxReasonLength ? reason : reason[..MaxReasonLength];
}

/// <summary>The refund left the pending state for the first time: orders, tickets and the ledger may follow it.</summary>
public sealed class PaymentRefundBookedDomainEvent(Guid refundId, DateTime bookedAtUtc) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;

    public DateTime BookedAtUtc { get; init; } = bookedAtUtc;
}

public sealed class PaymentRefundStatusChangedDomainEvent(Guid refundId, PaymentRefundStatus status, DateTime changedAtUtc) : DomainEvent
{
    public Guid RefundId { get; init; } = refundId;

    public PaymentRefundStatus Status { get; init; } = status;

    public DateTime ChangedAtUtc { get; init; } = changedAtUtc;
}

public interface IPaymentRefundRepository
{
    Task<PaymentRefund?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentRefund>> GetForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentRefund>> GetDueAsync(DateTime utcNow, int take, CancellationToken cancellationToken = default);

    void Insert(PaymentRefund refund);
}
