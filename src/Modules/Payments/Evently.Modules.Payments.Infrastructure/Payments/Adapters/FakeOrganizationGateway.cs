using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Infrastructure.Payments.FakeGateway;

namespace Evently.Modules.Payments.Infrastructure.Payments.Adapters;

internal sealed record FakeConnectionCredentials(
    [property: JsonPropertyName("apiKey")] string? ApiKey,
    [property: JsonPropertyName("webhookSecret")] string? WebhookSecret);

internal sealed class FakeOrganizationGateway(
    FakePaymentGateway sharedFake,
    FakeConnectionCredentials credentials) : IPaymentGateway
{
    public string Provider => FakePaymentGateway.ProviderName;

    public Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default)
    {
        if (credentials.ApiKey is not null && credentials.ApiKey.StartsWith("degrade_", StringComparison.Ordinal))
        {
            throw new GatewayAuthenticationException("Simulated revoked organization API key.");
        }

        return sharedFake.OpenSessionAsync(request, cancellationToken);
    }

    public Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        if (credentials.ApiKey is not null && credentials.ApiKey.StartsWith("degrade_", StringComparison.Ordinal))
        {
            throw new GatewayAuthenticationException("Simulated revoked organization API key.");
        }

        return sharedFake.GetStateAsync(transactionReference, cancellationToken);
    }

    public Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default) =>
        sharedFake.CancelAsync(transactionReference, cancellationToken);

    public Task<GatewayRefundResult> RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default) =>
        credentials.ApiKey is not null && credentials.ApiKey.StartsWith("degrade_", StringComparison.Ordinal)
            ? throw new GatewayAuthenticationException("Simulated revoked organization API key.")
            : sharedFake.RefundAsync(transactionReference, amount, currency, refundId, cancellationToken);

    public Task<GatewayMoneyBack> GetMoneyBackAsync(string transactionReference, CancellationToken cancellationToken = default) =>
        sharedFake.GetMoneyBackAsync(transactionReference, cancellationToken);

    public static GatewayVerificationResult Verify(FakeConnectionCredentials credentials)
    {
        if (string.IsNullOrWhiteSpace(credentials.ApiKey) ||
            credentials.ApiKey.StartsWith("invalid_", StringComparison.Ordinal))
        {
            return new GatewayVerificationResult(false, "API key was rejected by the gateway dry-run check.", null);
        }

        string key = credentials.ApiKey.Trim();
        int lastSeparator = key.LastIndexOf('_');
        string merchant = lastSeparator > 0 ? key[..lastSeparator] : key;

        return new GatewayVerificationResult(true, null, ICredentialVault.ComputeSha256Hex($"fake:{merchant}"));
    }

    public static string SignWebhook(string payload, string secret, DateTimeOffset timestamp)
    {
        long unix = timestamp.ToUnixTimeSeconds();
        string signedPayload = $"{unix}.{payload}";
        byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signedPayload));
        return $"t={unix},v1={Convert.ToHexStringLower(hash)}";
    }

    public static WebhookReadResult ReadWebhook(
        string payload,
        string? signatureHeader,
        string? activeSecret,
        string? previousSecret,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return new WebhookReadResult(false, null, null);
        }

        long? timestamp = null;
        string? sigHex = null;
        foreach (string part in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.StartsWith("t=", StringComparison.Ordinal) &&
                long.TryParse(part[2..], NumberStyles.Integer, CultureInfo.InvariantCulture, out long t))
            {
                timestamp = t;
            }
            else if (part.StartsWith("v1=", StringComparison.Ordinal))
            {
                sigHex = part[3..];
            }
        }

        if (timestamp is null || string.IsNullOrWhiteSpace(sigHex))
        {
            return new WebhookReadResult(false, null, null);
        }

        long delta = Math.Abs(utcNow.ToUnixTimeSeconds() - timestamp.Value);
        if (delta > 300)
        {
            return new WebhookReadResult(false, null, null);
        }

        string signedPayload = $"{timestamp.Value}.{payload}";
        bool authentic = Matches(signedPayload, sigHex, activeSecret) ||
                         Matches(signedPayload, sigHex, previousSecret);
        if (!authentic)
        {
            return new WebhookReadResult(false, null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(payload);
            string? reference = doc.RootElement.TryGetProperty("transactionReference", out JsonElement refEl)
                ? refEl.GetString()
                : null;
            string? eventType = doc.RootElement.TryGetProperty("eventType", out JsonElement typeEl)
                ? typeEl.GetString()
                : "payment.updated";

            return new WebhookReadResult(true, reference, eventType);
        }
        catch (JsonException)
        {
            return new WebhookReadResult(false, null, null);
        }
    }

    private static bool Matches(string signedPayload, string sigHex, string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        byte[] expected = Encoding.UTF8.GetBytes(
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signedPayload))));
        byte[] actual = Encoding.UTF8.GetBytes(sigHex.Trim().ToLowerInvariant());

        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
