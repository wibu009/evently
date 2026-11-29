#pragma warning disable CA1054 // PayOS canonical HMAC signing operates on raw string URLs.

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;

namespace Evently.Modules.Ticketing.Infrastructure.Payments.Adapters;

internal sealed record PayOsCredentials(
    [property: JsonPropertyName("clientId")] string ClientId,
    [property: JsonPropertyName("apiKey")] string ApiKey,
    [property: JsonPropertyName("checksumKey")] string ChecksumKey);

/// <summary>
/// PayOS (VietQR) v2 REST adapter for Vietnamese organizers. Base URL is hardcoded to the
/// official PayOS merchant host to prevent SSRF. VietQR transfers cannot be refunded through PayOS
/// (<see cref="SupportsRefunds"/> is false): the seller is asked to pay the buyer back by bank transfer.
/// </summary>
internal sealed class PayOsPaymentGateway(
    HttpClient httpClient,
    PayOsCredentials credentials) : IPaymentGateway
{
    public const string ProviderName = "payos";
    public static readonly Uri BaseAddress = new("https://api-merchant.payos.vn/");

    public string Provider => ProviderName;

    public async Task<GatewaySession> OpenSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(request.Currency, "VND", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"PayOS only settles VND orders (received {request.Currency}).");
        }

        if (request.ExistingTransactionReference is not null)
        {
            GatewayPaymentState current = await GetStateAsync(request.ExistingTransactionReference, cancellationToken);
            return new GatewaySession(request.ExistingTransactionReference, request.ExistingTransactionReference, current);
        }

        long orderCode = NewOrderCode();
        long amount = decimal.ToInt64(decimal.Round(request.Amount, 0, MidpointRounding.AwayFromZero));
        string description = $"EV {orderCode % 100000000}";
        string returnUrl = request.ReturnUrl ?? "https://evently.local/orders";
        string cancelUrl = request.CancelUrl ?? returnUrl;
        string signature = SignCreateRequest(amount, cancelUrl, description, orderCode, returnUrl, credentials.ChecksumKey);

        using HttpRequestMessage httpRequest = CreateRequest(HttpMethod.Post, "v2/payment-requests");
        httpRequest.Content = JsonContent.Create(new
        {
            orderCode,
            amount,
            description,
            cancelUrl,
            returnUrl,
            signature
        });

        using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        PayOsResponse<PayOsCreateData>? body = await response.Content.ReadFromJsonAsync<PayOsResponse<PayOsCreateData>>(cancellationToken);
        if (body is null || !string.Equals(body.Code, "00", StringComparison.Ordinal) || body.Data is null)
        {
            throw new InvalidOperationException($"PayOS rejected session creation: {body?.Desc ?? "Unknown error"}");
        }

        string reference = orderCode.ToString(CultureInfo.InvariantCulture);
        return new GatewaySession(
            reference,
            body.Data.PaymentLinkId ?? reference,
            new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer),
            body.Data.CheckoutUrl,
            body.Data.QrCode);
    }

    public async Task<GatewayPaymentState> GetStateAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage httpRequest = CreateRequest(HttpMethod.Get, $"v2/payment-requests/{Uri.EscapeDataString(transactionReference)}");
        using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        PayOsResponse<PayOsStatusData>? body = await response.Content.ReadFromJsonAsync<PayOsResponse<PayOsStatusData>>(cancellationToken);
        if (body?.Data is null)
        {
            return new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer);
        }

        return MapStatus(body.Data);
    }

    public async Task<GatewayPaymentState> CancelAsync(string transactionReference, CancellationToken cancellationToken = default)
    {
        GatewayPaymentState current = await GetStateAsync(transactionReference, cancellationToken);
        if (current.Status is GatewayPaymentStatus.Succeeded or GatewayPaymentStatus.Canceled)
        {
            return current;
        }

        using HttpRequestMessage httpRequest = CreateRequest(HttpMethod.Post, $"v2/payment-requests/{Uri.EscapeDataString(transactionReference)}/cancel");
        httpRequest.Content = JsonContent.Create(new { cancellationReason = "Expired or canceled by customer" });
        using HttpResponseMessage response = await httpClient.SendAsync(httpRequest, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException("PayOS credentials were rejected during cancellation.");
        }

        return await GetStateAsync(transactionReference, cancellationToken);
    }

    /// <summary>VietQR payments are bank transfers: PayOS cannot send money back.</summary>
    public bool SupportsRefunds => false;

    public Task RefundAsync(string transactionReference, decimal amount, string currency, Guid refundId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            $"PayOS payment {transactionReference} cannot be refunded through the gateway (refund {refundId}); the seller refunds the buyer by bank transfer.");

    public static async Task<GatewayVerificationResult> VerifyAsync(
        HttpClient httpClient,
        PayOsCredentials credentials,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(credentials.ClientId) ||
            string.IsNullOrWhiteSpace(credentials.ApiKey) ||
            string.IsNullOrWhiteSpace(credentials.ChecksumKey))
        {
            return new GatewayVerificationResult(false, "Client ID, API key, and Checksum key are all required for PayOS.", null);
        }

        // Probe a deterministic nonexistent orderCode: PayOS returns 401/403 on bad keys and
        // 200 (with code != 00) or 404 when authentication succeeds.
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(BaseAddress, "v2/payment-requests/0"));
        request.Headers.Add("x-client-id", credentials.ClientId.Trim());
        request.Headers.Add("x-api-key", credentials.ApiKey.Trim());

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return new GatewayVerificationResult(false, "PayOS rejected the Client ID or API Key.", null);
            }

            return new GatewayVerificationResult(true, null, ICredentialVault.ComputeSha256Hex($"payos:{credentials.ClientId.Trim()}"));
        }
        catch (HttpRequestException ex)
        {
            return new GatewayVerificationResult(false, $"Could not reach PayOS: {ex.Message}", null);
        }
    }

    /// <summary>
    /// Registers Evently's webhook on the seller's payment channel (POST /confirm-webhook), so the seller never copies a
    /// URL. PayOS checks the keys, sends a signed test delivery to the URL and answers with the linked bank account.
    /// </summary>
    public static async Task<WebhookRegistrationResult> RegisterWebhookAsync(
        HttpClient httpClient,
        PayOsCredentials credentials,
        string webhookUrl,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(BaseAddress, "confirm-webhook"));
        request.Headers.Add("x-client-id", credentials.ClientId.Trim());
        request.Headers.Add("x-api-key", credentials.ApiKey.Trim());
        request.Content = JsonContent.Create(new { webhookUrl });

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            PayOsResponse<PayOsWebhookData>? body = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<PayOsResponse<PayOsWebhookData>>(cancellationToken)
                : null;

            if (body is not { Code: "00" })
            {
                return new WebhookRegistrationResult(false, null, $"PayOS did not accept the webhook (HTTP {(int)response.StatusCode}{(body?.Desc is { } desc ? $": {desc}" : string.Empty)}).");
            }

            return new WebhookRegistrationResult(true, DescribeAccount(body.Data), null);
        }
        catch (HttpRequestException ex)
        {
            return new WebhookRegistrationResult(false, null, $"Could not reach PayOS: {ex.Message}");
        }
        catch (JsonException)
        {
            return new WebhookRegistrationResult(false, null, "PayOS answered with an unexpected response.");
        }
    }

    private static string? DescribeAccount(PayOsWebhookData? data)
    {
        if (data is null || string.IsNullOrWhiteSpace(data.AccountNumber))
        {
            return null;
        }

        string digits = data.AccountNumber.Trim();
        string masked = digits.Length <= 4 ? digits : $"****{digits[^4..]}";
        string?[] parts = [data.ShortName ?? data.Name, data.AccountName, masked];

        return string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

    public static WebhookReadResult ReadWebhook(string payload, string checksumKey, string? previousChecksumKey = null)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Object)
            {
                return new WebhookReadResult(false, null, null);
            }

            string? signature = root.TryGetProperty("signature", out JsonElement sigEl) ? sigEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(signature))
            {
                return new WebhookReadResult(false, null, null);
            }

            string canonical = BuildCanonicalDataString(data);
            bool matches = VerifyHmacHex(canonical, checksumKey, signature) ||
                           (!string.IsNullOrWhiteSpace(previousChecksumKey) && VerifyHmacHex(canonical, previousChecksumKey, signature));

            if (!matches)
            {
                return new WebhookReadResult(false, null, null);
            }

            string? orderCode = null;
            if (data.TryGetProperty("orderCode", out JsonElement codeEl))
            {
                orderCode = codeEl.ValueKind == JsonValueKind.Number
                    ? codeEl.GetInt64().ToString(CultureInfo.InvariantCulture)
                    : codeEl.GetString();
            }

            string? eventCode = root.TryGetProperty("code", out JsonElement codeProp) ? codeProp.GetString() : "payos.webhook";
            return new WebhookReadResult(true, orderCode, eventCode);
        }
        catch (JsonException)
        {
            return new WebhookReadResult(false, null, null);
        }
    }

    public static string SignCreateRequest(
        long amount,
        string cancelUrl,
        string description,
        long orderCode,
        string returnUrl,
        string checksumKey)
    {
        string canonical = $"amount={amount}&cancelUrl={cancelUrl}&description={description}&orderCode={orderCode}&returnUrl={returnUrl}";
        return ComputeHmacHex(canonical, checksumKey);
    }

    public static string BuildCanonicalDataString(JsonElement data)
    {
        SortedDictionary<string, string> sorted = new(StringComparer.Ordinal);
        foreach (JsonProperty prop in data.EnumerateObject())
        {
            string value = prop.Value.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => prop.Value.GetRawText()
            };
            sorted[prop.Name] = value;
        }

        return string.Join('&', sorted.Select(kv => $"{kv.Key}={kv.Value}"));
    }

    public static string ComputeHmacHex(string data, string secretKey)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(secretKey);
        byte[] dataBytes = Encoding.UTF8.GetBytes(data);
        byte[] hash = HMACSHA256.HashData(keyBytes, dataBytes);
        return Convert.ToHexStringLower(hash);
    }

    public static bool VerifyHmacHex(string data, string secretKey, string expectedHex)
    {
        string computed = ComputeHmacHex(data, secretKey);
        byte[] a = Encoding.UTF8.GetBytes(computed);
        byte[] b = Encoding.UTF8.GetBytes(expectedHex.Trim().ToLowerInvariant());
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativePath)
    {
        var request = new HttpRequestMessage(method, new Uri(BaseAddress, relativePath));
        request.Headers.Add("x-client-id", credentials.ClientId);
        request.Headers.Add("x-api-key", credentials.ApiKey);
        return request;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new GatewayAuthenticationException("PayOS rejected the organization's API credentials.");
        }

        if (!response.IsSuccessStatusCode)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new GatewayUnavailableException($"PayOS HTTP {(int)response.StatusCode}: {body}");
        }
    }

    /// <summary>
    /// A fresh random PayOS order code (positive, below 2^53 as PayOS requires). Deriving it from the
    /// time-ordered order id left only ~12 random bits, so concurrent checkouts collided.
    /// </summary>
    private static long NewOrderCode()
    {
        const ulong Min = 1_000_000UL;
        const ulong Max = 9_007_199_254_740_991UL;
        ulong random = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));
        return (long)(Min + (random % (Max - Min)));
    }

    private static GatewayPaymentState MapStatus(PayOsStatusData data) =>
        data.Status?.ToUpperInvariant() switch
        {
            "PAID" => new GatewayPaymentState(GatewayPaymentStatus.Succeeded, data.AmountPaid, "VND"),
            "CANCELLED" => new GatewayPaymentState(GatewayPaymentStatus.Canceled),
            "PROCESSING" => new GatewayPaymentState(GatewayPaymentStatus.Processing),
            _ => new GatewayPaymentState(GatewayPaymentStatus.AwaitingCustomer)
        };

    private sealed record PayOsResponse<T>(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("desc")] string? Desc,
        [property: JsonPropertyName("data")] T? Data);

    private sealed record PayOsCreateData(
        [property: JsonPropertyName("paymentLinkId")] string? PaymentLinkId,
        [property: JsonPropertyName("checkoutUrl")] string? CheckoutUrl,
        [property: JsonPropertyName("qrCode")] string? QrCode);

    private sealed record PayOsWebhookData(
        [property: JsonPropertyName("accountNumber")] string? AccountNumber,
        [property: JsonPropertyName("accountName")] string? AccountName,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("shortName")] string? ShortName);

    private sealed record PayOsStatusData(
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("amountPaid")] decimal AmountPaid);
}
