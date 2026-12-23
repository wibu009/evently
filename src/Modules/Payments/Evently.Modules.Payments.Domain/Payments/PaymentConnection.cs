using System.Text.RegularExpressions;
using Evently.Common.Domain;

namespace Evently.Modules.Payments.Domain.Payments;

/// <summary>
/// An organization's own payment gateway connection (BYOPG). Funds flow directly from fans to
/// the seller's PSP account. Secret credentials are stored exclusively as envelope-encrypted JSON
/// with AAD bound to the organization, connection id, and provider.
/// </summary>
public sealed partial class PaymentConnection : Entity
{
    public const int MaxLabelLength = 80;
    public const int MaxPublishableKeyLength = 256;
    public const int MaxKeyHintLength = 40;
    public const int MaxFingerprintLength = 64;
    public const int MaxErrorLength = 500;
    public const int WebhookSecretOverlapHours = 24;
    public const int MaxExternalAccountIdLength = 64;
    public const int MaxPayoutDestinationLength = 160;

    private PaymentConnection()
    {
    }

    public Guid Id { get; private init; }

    public Guid OrganizationId { get; private init; }

    public PaymentConnectionProvider Provider { get; private init; }

    public PaymentConnectionMode Mode { get; private set; }

    public PaymentConnectionStatus Status { get; private set; }

    public string DisplayLabel { get; private set; } = string.Empty;

    /// <summary>Comma-separated uppercase ISO 4217 currency codes supported by this connection.</summary>
    public string SupportedCurrencies { get; private set; } = string.Empty;

    /// <summary>Browser-safe public key (for example, Stripe publishable key). Never holds secrets.</summary>
    public string? PublishableKey { get; private set; }

    /// <summary>Masked non-sensitive hint for display in Studio (for example, <c>sk_live_...9a2f</c>).</summary>
    public string? KeyHint { get; private set; }

    /// <summary>Envelope-encrypted JSON payload containing the gateway secrets.</summary>
    public string EncryptedCredentials { get; private set; } = string.Empty;

    /// <summary>Previous encrypted webhook secret kept valid during key rotation.</summary>
    public string? PreviousWebhookSecretEncrypted { get; private set; }

    public DateTime? PreviousWebhookSecretExpiresAtUtc { get; private set; }

    /// <summary>SHA-256 hex digest of the seller's merchant or account identifier.</summary>
    public string? MerchantFingerprint { get; private set; }

    public int KeyVersion { get; private set; }

    public DateTime? LastVerifiedAtUtc { get; private set; }

    public string? LastError { get; private set; }

    public DateTime? CooldownUntilUtc { get; private set; }

    /// <summary>
    /// When new orders start to use this connection; null until it is verified for the first time. A connection that would
    /// move money to another account waits, so an owner can still stop it. It never changes afterwards: checking or rotating
    /// keys does not make an older connection take over again.
    /// </summary>
    public DateTime? ActiveFromUtc { get; private set; }

    /// <summary>The seller's account at the provider (Stripe <c>acct_…</c>), for connections made without keys.</summary>
    public string? ExternalAccountId { get; private set; }

    /// <summary>Where ticket money lands, masked for display (for example, <c>MB Bank · NGUYEN VAN A · ****6789</c>).</summary>
    public string? PayoutDestination { get; private set; }

    /// <summary>Evently registered its webhook with the provider itself; otherwise the seller pastes the URL.</summary>
    public bool WebhookAutoRegistered { get; private set; }

    public DateTime CreatedAtUtc { get; private init; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static Result<PaymentConnection> Create(
        Guid id,
        Guid organizationId,
        PaymentConnectionProvider provider,
        PaymentConnectionMode mode,
        string displayLabel,
        IEnumerable<string> currencies,
        string? publishableKey,
        string? keyHint,
        string encryptedCredentials,
        string? merchantFingerprint,
        DateTime utcNow,
        string? externalAccountId = null)
    {
        if (!Enum.IsDefined(provider))
        {
            return Result.Failure<PaymentConnection>(PaymentConnectionErrors.InvalidProvider);
        }

        if (!Enum.IsDefined(mode))
        {
            return Result.Failure<PaymentConnection>(PaymentConnectionErrors.InvalidMode);
        }

        string label = displayLabel?.Trim() ?? string.Empty;
        if (label.Length is 0 or > MaxLabelLength)
        {
            return Result.Failure<PaymentConnection>(PaymentConnectionErrors.InvalidLabel(MaxLabelLength));
        }

        string? normalizedCurrencies = NormalizeCurrencies(currencies);
        if (normalizedCurrencies is null)
        {
            return Result.Failure<PaymentConnection>(PaymentConnectionErrors.InvalidCurrencies);
        }

        var connection = new PaymentConnection
        {
            Id = id == Guid.Empty ? Guid.CreateVersion7() : id,
            OrganizationId = organizationId,
            Provider = provider,
            Mode = mode,
            Status = PaymentConnectionStatus.PendingVerification,
            DisplayLabel = label,
            SupportedCurrencies = normalizedCurrencies,
            PublishableKey = TrimToMax(publishableKey, MaxPublishableKeyLength),
            KeyHint = TrimToMax(keyHint, MaxKeyHintLength),
            EncryptedCredentials = encryptedCredentials,
            MerchantFingerprint = TrimToMax(merchantFingerprint, MaxFingerprintLength),
            ExternalAccountId = TrimToMax(externalAccountId, MaxExternalAccountIdLength),
            KeyVersion = 1,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

        connection.RaiseDomainEvent(new PaymentConnectionCreatedDomainEvent(
            connection.Id,
            connection.OrganizationId,
            connection.Provider.ToString(),
            connection.Mode.ToString()));

        return connection;
    }

    public void MarkVerified(
        DateTime utcNow,
        string? merchantFingerprint = null,
        DateTime? cooldownUntilUtc = null,
        DateTime? activeFromUtc = null)
    {
        bool firstVerification = ActiveFromUtc is null;
        ActiveFromUtc ??= activeFromUtc ?? utcNow;
        Status = PaymentConnectionStatus.Active;
        LastVerifiedAtUtc = utcNow;
        LastError = null;
        UpdatedAtUtc = utcNow;

        if (!string.IsNullOrWhiteSpace(merchantFingerprint))
        {
            MerchantFingerprint = TrimToMax(merchantFingerprint, MaxFingerprintLength);
        }

        if (cooldownUntilUtc is not null)
        {
            CooldownUntilUtc = cooldownUntilUtc;
        }

        RaiseDomainEvent(new PaymentConnectionVerifiedDomainEvent(Id, OrganizationId));

        if (firstVerification)
        {
            RaiseDomainEvent(new PaymentConnectionAlertDomainEvent(Id, OrganizationId, PaymentConnectionAlert.Connected));
        }
    }

    public void MarkNeedsAction(string reason, DateTime utcNow)
    {
        string trimmed = string.IsNullOrWhiteSpace(reason) ? "Gateway authentication or health check failed." : reason.Trim();
        string truncated = trimmed.Length > MaxErrorLength ? trimmed[..MaxErrorLength] : trimmed;

        Status = PaymentConnectionStatus.NeedsAction;
        LastError = truncated;
        UpdatedAtUtc = utcNow;

        RaiseDomainEvent(new PaymentConnectionDegradedDomainEvent(
            Id,
            OrganizationId,
            Provider.ToString(),
            truncated));
    }

    public Result RotateCredentials(
        string encryptedCredentials,
        string? publishableKey,
        string? keyHint,
        string? merchantFingerprint,
        string? previousWebhookSecretEncrypted,
        DateTime utcNow)
    {
        if (Status == PaymentConnectionStatus.Disabled)
        {
            return Result.Failure(PaymentConnectionErrors.AlreadyDisabled);
        }

        EncryptedCredentials = encryptedCredentials;
        PublishableKey = TrimToMax(publishableKey, MaxPublishableKeyLength);
        KeyHint = TrimToMax(keyHint, MaxKeyHintLength);
        MerchantFingerprint = TrimToMax(merchantFingerprint, MaxFingerprintLength) ?? MerchantFingerprint;

        if (!string.IsNullOrWhiteSpace(previousWebhookSecretEncrypted))
        {
            PreviousWebhookSecretEncrypted = previousWebhookSecretEncrypted;
            PreviousWebhookSecretExpiresAtUtc = utcNow.AddHours(WebhookSecretOverlapHours);
        }

        KeyVersion++;
        Status = PaymentConnectionStatus.PendingVerification;
        LastError = null;
        UpdatedAtUtc = utcNow;

        RaiseDomainEvent(new PaymentConnectionRotatedDomainEvent(
            Id,
            OrganizationId,
            Provider.ToString(),
            KeyVersion));
        RaiseDomainEvent(new PaymentConnectionAlertDomainEvent(Id, OrganizationId, PaymentConnectionAlert.KeysReplaced));

        return Result.Success();
    }

    /// <summary>The provider is still collecting the seller's details (for example, Stripe onboarding not finished).</summary>
    public void MarkAwaitingSeller(string? missing, DateTime utcNow)
    {
        if (Status == PaymentConnectionStatus.Disabled)
        {
            return;
        }

        Status = PaymentConnectionStatus.PendingVerification;
        LastError = string.IsNullOrWhiteSpace(missing) ? null : TrimToMax(missing, MaxErrorLength);
        UpdatedAtUtc = utcNow;

        RaiseDomainEvent(new PaymentConnectionAwaitingSellerDomainEvent(Id, OrganizationId));
    }

    public void RecordPayoutDestination(string? destination, DateTime utcNow)
    {
        PayoutDestination = TrimToMax(destination, MaxPayoutDestinationLength) ?? PayoutDestination;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>The currencies Evently may charge through this account now; other modules only hear of it when that changed.</summary>
    public void UpdateSupportedCurrencies(IEnumerable<string> currencies, DateTime utcNow)
    {
        string? normalized = NormalizeCurrencies(currencies);
        if (normalized is null || normalized == SupportedCurrencies)
        {
            return;
        }

        SupportedCurrencies = normalized;
        UpdatedAtUtc = utcNow;

        if (Status == PaymentConnectionStatus.Active)
        {
            RaiseDomainEvent(new PaymentConnectionVerifiedDomainEvent(Id, OrganizationId));
        }
    }

    public void RecordWebhookRegistration(bool registered, DateTime utcNow)
    {
        WebhookAutoRegistered = registered;
        UpdatedAtUtc = utcNow;
    }

    public Result Disable(DateTime utcNow)
    {
        if (Status == PaymentConnectionStatus.Disabled)
        {
            return Result.Failure(PaymentConnectionErrors.AlreadyDisabled);
        }

        Status = PaymentConnectionStatus.Disabled;
        UpdatedAtUtc = utcNow;

        RaiseDomainEvent(new PaymentConnectionDisabledDomainEvent(Id, OrganizationId));
        RaiseDomainEvent(new PaymentConnectionAlertDomainEvent(Id, OrganizationId, PaymentConnectionAlert.Disabled));

        return Result.Success();
    }

    /// <summary>New orders may be paid through this connection.</summary>
    public bool TakesNewPayments(DateTime utcNow) => Status == PaymentConnectionStatus.Active && ActiveFromUtc <= utcNow;

    /// <summary>Verified, but still in the waiting period during which an owner can stop it.</summary>
    public bool IsWaiting(DateTime utcNow) => Status == PaymentConnectionStatus.Active && ActiveFromUtc > utcNow;

    public bool SupportsCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            return false;
        }

        string target = currency.Trim().ToUpperInvariant();
        return SupportedCurrencies
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(target, StringComparer.OrdinalIgnoreCase);
    }

    public bool HasActivePreviousWebhookSecret(DateTime utcNow) =>
        !string.IsNullOrWhiteSpace(PreviousWebhookSecretEncrypted) &&
        PreviousWebhookSecretExpiresAtUtc is not null &&
        utcNow <= PreviousWebhookSecretExpiresAtUtc.Value;

    public static string ProviderKey(PaymentConnectionProvider provider) => provider switch
    {
        PaymentConnectionProvider.Fake => "fake",
        PaymentConnectionProvider.Stripe => "stripe",
        PaymentConnectionProvider.PayOs => "payos",
        PaymentConnectionProvider.VnPay => "vnpay",
        PaymentConnectionProvider.StripeConnect => "stripe-connect",
        _ => "unknown"
    };

    private static string? NormalizeCurrencies(IEnumerable<string> currencies)
    {
        List<string> list = [];
        foreach (string raw in currencies ?? [])
        {
            string code = raw?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!CurrencyCodePattern().IsMatch(code))
            {
                return null;
            }

            if (!list.Contains(code, StringComparer.Ordinal))
            {
                list.Add(code);
            }
        }

        return list.Count == 0 ? null : string.Join(',', list);
    }

    private static string? TrimToMax(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyCodePattern();
}
