using Evently.Common.Domain;

namespace Evently.Modules.Ticketing.Domain.Revenue;

public enum FeeBillingMode
{
    MonthlyInvoice = 0,
    PrepaidCredits = 1
}

public enum FeeSettlementSource
{
    AutoSplit = 0,
    InvoicePayment = 1,
    CreditTopUp = 2
}

/// <summary>
/// Tracks platform fees owed by or credited to an organization when funds flow directly to the
/// seller's payment gateway (BYOPG). Unverified organizations above the free threshold operate on
/// prepaid credits; verified organizations settle monthly invoices within a 14-day grace period.
/// </summary>
public sealed class SellerFeeAccount : Entity
{
    public const int GracePeriodDays = 14;

    private SellerFeeAccount()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    public string Currency { get; private init; } = string.Empty;

    public FeeBillingMode BillingMode { get; private set; }

    public decimal CreditBalance { get; private set; }

    public decimal UnpaidFeeBalance { get; private set; }

    public DateTime? GracePeriodEndsAtUtc { get; private set; }

    public bool BillingBlocked { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static SellerFeeAccount Create(Guid organizationId, string currency, FeeBillingMode billingMode, DateTime utcNow)
    {
        return new SellerFeeAccount
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            Currency = currency.Trim().ToUpperInvariant(),
            BillingMode = billingMode,
            CreditBalance = decimal.Zero,
            UnpaidFeeBalance = decimal.Zero,
            GracePeriodEndsAtUtc = null,
            BillingBlocked = false,
            UpdatedAtUtc = utcNow
        };
    }

    public void RecordFeeAccrued(decimal fee, bool isVerified, bool autoSettled, DateTime utcNow)
    {
        if (fee <= decimal.Zero)
        {
            return;
        }

        BillingMode = isVerified ? FeeBillingMode.MonthlyInvoice : FeeBillingMode.PrepaidCredits;
        UpdatedAtUtc = utcNow;

        if (autoSettled)
        {
            return;
        }

        if (CreditBalance >= fee)
        {
            CreditBalance -= fee;
            return;
        }

        decimal uncovered = fee - CreditBalance;
        CreditBalance = decimal.Zero;
        UnpaidFeeBalance += uncovered;

        if (!isVerified)
        {
            BillingBlocked = true;
            GracePeriodEndsAtUtc ??= utcNow;
        }
        else
        {
            GracePeriodEndsAtUtc ??= utcNow.AddDays(GracePeriodDays);
        }
    }

    public void RecordFeeRefunded(decimal feeRefund, DateTime utcNow)
    {
        if (feeRefund <= decimal.Zero)
        {
            return;
        }

        UpdatedAtUtc = utcNow;

        if (UnpaidFeeBalance >= feeRefund)
        {
            UnpaidFeeBalance -= feeRefund;
            if (UnpaidFeeBalance == decimal.Zero)
            {
                GracePeriodEndsAtUtc = null;
                BillingBlocked = false;
            }
            return;
        }

        decimal surplus = feeRefund - UnpaidFeeBalance;
        UnpaidFeeBalance = decimal.Zero;
        GracePeriodEndsAtUtc = null;
        BillingBlocked = false;
        CreditBalance += surplus;
    }

    public Result TopUpCredits(decimal amount, DateTime utcNow)
    {
        if (amount <= decimal.Zero)
        {
            return Result.Failure(FeeAccountErrors.InvalidAmount);
        }

        UpdatedAtUtc = utcNow;

        if (UnpaidFeeBalance > decimal.Zero)
        {
            decimal applied = decimal.Min(amount, UnpaidFeeBalance);
            UnpaidFeeBalance -= applied;
            amount -= applied;

            if (UnpaidFeeBalance == decimal.Zero)
            {
                GracePeriodEndsAtUtc = null;
                BillingBlocked = false;
            }
        }

        CreditBalance += amount;
        return Result.Success();
    }

    public Result RecordSettlement(decimal amount, DateTime utcNow)
    {
        if (amount <= decimal.Zero)
        {
            return Result.Failure(FeeAccountErrors.InvalidAmount);
        }

        UpdatedAtUtc = utcNow;

        if (amount >= UnpaidFeeBalance)
        {
            decimal over = amount - UnpaidFeeBalance;
            UnpaidFeeBalance = decimal.Zero;
            GracePeriodEndsAtUtc = null;
            BillingBlocked = false;
            CreditBalance += over;
        }
        else
        {
            UnpaidFeeBalance -= amount;
        }

        return Result.Success();
    }

    public void EvaluateBlock(DateTime utcNow)
    {
        if (UnpaidFeeBalance > decimal.Zero && GracePeriodEndsAtUtc is not null && utcNow > GracePeriodEndsAtUtc.Value)
        {
            BillingBlocked = true;
            UpdatedAtUtc = utcNow;
        }
        else if (UnpaidFeeBalance == decimal.Zero && BillingBlocked)
        {
            BillingBlocked = false;
            GracePeriodEndsAtUtc = null;
            UpdatedAtUtc = utcNow;
        }
    }
}

/// <summary>Append-only audit trail of fee settlements and prepaid credit top-ups.</summary>
public sealed class FeeSettlement : Entity
{
    private FeeSettlement()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    public string Currency { get; private init; } = string.Empty;

    public FeeSettlementSource Source { get; private init; }

    public decimal Amount { get; private init; }

    public string Reference { get; private init; } = string.Empty;

    public Guid RecordedBy { get; private init; }

    public DateTime OccurredAtUtc { get; private init; }

    public static FeeSettlement Create(
        Guid organizationId,
        string currency,
        FeeSettlementSource source,
        decimal amount,
        string reference,
        Guid recordedBy,
        DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            OrganizationId = organizationId,
            Currency = currency.Trim().ToUpperInvariant(),
            Source = source,
            Amount = amount,
            Reference = reference.Trim().Length > 120 ? reference.Trim()[..120] : reference.Trim(),
            RecordedBy = recordedBy,
            OccurredAtUtc = utcNow
        };
}

public static class FeeAccountErrors
{
    public static readonly Error InvalidAmount =
        Error.Problem("FeeAccounts.InvalidAmount", "The settlement or top-up amount must be greater than zero");

    public static readonly Error InvalidCurrency =
        Error.Problem("FeeAccounts.InvalidCurrency", "Specify a valid 3-letter currency code");

    public static readonly Error InvalidReference =
        Error.Problem("FeeAccounts.InvalidReference", "Provide a settlement or payment reference");
}

public interface ISellerFeeAccountRepository
{
    Task<SellerFeeAccount?> GetAsync(Guid organizationId, string currency, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SellerFeeAccount>> GetByOrganizationAsync(Guid organizationId, CancellationToken cancellationToken = default);

    Task<bool> IsOrganizationBlockedAsync(Guid organizationId, CancellationToken cancellationToken = default);

    void Insert(SellerFeeAccount account);

    void InsertSettlement(FeeSettlement settlement);
}
