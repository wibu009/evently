using System.Net.Http.Json;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Domain.Payments;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class HttpPaymentsServiceClient(
    HttpClient httpClient,
    IOptions<TicketingPaymentsOptions> options,
    ILogger<HttpPaymentsServiceClient> logger) : IPaymentsServiceClient
{
    private const string ApiKeyHeader = "X-Internal-Api-Key";

    public async Task<Result<Guid>> CreatePaymentAsync(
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
        using var request = new HttpRequestMessage(HttpMethod.Post, "internal/payments");
        request.Headers.Add(ApiKeyHeader, options.Value.InternalApiKey);
        request.Content = JsonContent.Create(new
        {
            orderId,
            organizationId,
            customerId,
            amount,
            currency,
            provider,
            paymentConnectionId,
            platformFeeCollected,
            paymentDueUtc
        });

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "Payments service CreatePayment for order {OrderId} failed with HTTP {StatusCode}",
                    orderId,
                    (int)response.StatusCode);
                return Result.Failure<Guid>(PaymentErrors.ServiceUnavailable);
            }

            CreatePaymentResponse? body = await response.Content.ReadFromJsonAsync<CreatePaymentResponse>(cancellationToken);
            return body is null
                ? Result.Failure<Guid>(PaymentErrors.ServiceUnavailable)
                : Result.Success(body.PaymentId);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Payments service unreachable during CreatePayment for order {OrderId}", orderId);
            return Result.Failure<Guid>(PaymentErrors.ServiceUnavailable);
        }
    }

    public async Task<Result<CancelPaymentOutcome>> CancelPaymentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"internal/payments/orders/{orderId}/cancel");
        request.Headers.Add(ApiKeyHeader, options.Value.InternalApiKey);

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "Payments service CancelPaymentForOrder for order {OrderId} failed with HTTP {StatusCode}",
                    orderId,
                    (int)response.StatusCode);
                return Result.Failure<CancelPaymentOutcome>(PaymentErrors.ServiceUnavailable);
            }

            CancelPaymentResponse? body = await response.Content.ReadFromJsonAsync<CancelPaymentResponse>(cancellationToken);
            return body is null
                ? Result.Failure<CancelPaymentOutcome>(PaymentErrors.ServiceUnavailable)
                : Result.Success(body.Outcome);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Payments service unreachable during CancelPaymentForOrder for order {OrderId}", orderId);
            return Result.Failure<CancelPaymentOutcome>(PaymentErrors.ServiceUnavailable);
        }
    }

    public async Task<Result> RefundOrderPaymentAsync(
        Guid orderId,
        string? reason,
        Guid refundId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"internal/payments/orders/{orderId}/refund");
        request.Headers.Add(ApiKeyHeader, options.Value.InternalApiKey);
        request.Content = JsonContent.Create(new { reason, refundId, amount });

        try
        {
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "Payments service RefundOrderPayment for order {OrderId} failed with HTTP {StatusCode}",
                    orderId,
                    (int)response.StatusCode);
                return Result.Failure(PaymentErrors.ServiceUnavailable);
            }

            return Result.Success();
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Payments service unreachable during RefundOrderPayment for order {OrderId}", orderId);
            return Result.Failure(PaymentErrors.ServiceUnavailable);
        }
    }

    private sealed record CreatePaymentResponse(Guid PaymentId);

    private sealed record CancelPaymentResponse(CancelPaymentOutcome Outcome);
}
