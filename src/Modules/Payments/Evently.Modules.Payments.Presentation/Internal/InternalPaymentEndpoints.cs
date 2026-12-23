using System.Security.Cryptography;
using System.Text;
using Evently.Common.Domain;
using Evently.Common.Presentation.Endpoints;
using Evently.Common.Presentation.Results;
using Evently.Modules.Payments.Application.Payments.CancelPaymentForOrder;
using Evently.Modules.Payments.Application.Payments.CreatePayment;
using Evently.Modules.Payments.Application.Payments.RefundOrderPayment;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;

namespace Evently.Modules.Payments.Presentation.Internal;

internal static class InternalApiKeyGuard
{
    internal const string HeaderName = "X-Internal-Api-Key";

    internal static bool IsAuthorized(HttpRequest request, IConfiguration configuration)
    {
        if (!request.Headers.TryGetValue(HeaderName, out Microsoft.Extensions.Primitives.StringValues provided))
        {
            return false;
        }

        // No fallback key: a missing setting must lock the internal API, not open it with a key everyone can read.
        string? expected = configuration["Payments:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            return false;
        }

        byte[] a = Encoding.UTF8.GetBytes(provided.ToString());
        byte[] b = Encoding.UTF8.GetBytes(expected);

        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}

internal sealed class CreatePaymentInternalEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("internal/payments", async (
                Request request,
                HttpRequest httpRequest,
                IConfiguration configuration,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                if (!InternalApiKeyGuard.IsAuthorized(httpRequest, configuration))
                {
                    return Results.Unauthorized();
                }

                Result<Guid> result = await sender.Send(
                    new CreatePaymentCommand(
                        request.OrderId,
                        request.OrganizationId,
                        request.CustomerId,
                        request.Amount,
                        request.Currency,
                        request.Provider,
                        request.PaymentConnectionId,
                        request.PlatformFeeCollected,
                        request.PaymentDueUtc),
                    cancellationToken);

                return result.Match(id => Results.Ok(new Response(id)), ApiResults.Problem);
            })
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Internal Create Payment");
    }

    internal sealed record Request(
        Guid OrderId,
        Guid OrganizationId,
        Guid CustomerId,
        decimal Amount,
        string Currency,
        string? Provider = null,
        Guid? PaymentConnectionId = null,
        decimal? PlatformFeeCollected = null,
        DateTime? PaymentDueUtc = null);

    internal sealed record Response(Guid PaymentId);
}

internal sealed class CancelPaymentForOrderInternalEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("internal/payments/orders/{orderId:guid}/cancel", async (
                Guid orderId,
                HttpRequest httpRequest,
                IConfiguration configuration,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                if (!InternalApiKeyGuard.IsAuthorized(httpRequest, configuration))
                {
                    return Results.Unauthorized();
                }

                Result<CancelPaymentForOrderResponse> result = await sender.Send(
                    new CancelPaymentForOrderCommand(orderId),
                    cancellationToken);

                return result.Match(Results.Ok, ApiResults.Problem);
            })
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Internal Cancel Payment For Order");
    }
}

internal sealed class RefundOrderPaymentInternalEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("internal/payments/orders/{orderId:guid}/refund", async (
                Guid orderId,
                Request? request,
                HttpRequest httpRequest,
                IConfiguration configuration,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                if (!InternalApiKeyGuard.IsAuthorized(httpRequest, configuration))
                {
                    return Results.Unauthorized();
                }

                Result result = await sender.Send(
                    new RefundOrderPaymentCommand(orderId, request?.Reason, request?.RefundId, request?.Amount),
                    cancellationToken);

                return result.Match(Results.NoContent, ApiResults.Problem);
            })
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithName("Internal Refund Order Payment");
    }

    internal sealed record Request(string? Reason = null, Guid? RefundId = null, decimal? Amount = null);
}
