using System.Globalization;
using Evently.Common.Application.Email;
using Evently.Modules.Payments.Application.Abstractions.Customers;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Domain.Customers;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

internal sealed record RefundContext(
    IPaymentGatewayResolver GatewayResolver,
    IPaymentRepository PaymentRepository,
    ICustomerReplicaStore CustomerReplicaStore,
    ISellerStore SellerStore,
    IEmailSender EmailSender);

internal static class GatewayRefund
{
    public const string NoGatewayProvider = "none";

    public static async Task ExecuteAsync(
        RefundContext context,
        Guid paymentId,
        Guid? paymentConnectionId,
        string provider,
        string transactionReference,
        decimal amount,
        string currency,
        Guid refundId,
        CancellationToken cancellationToken)
    {
        if (provider == NoGatewayProvider || amount <= decimal.Zero)
        {
            return;
        }

        ResolvedPaymentGateway? resolved = await context.GatewayResolver.ResolveForPaymentAsync(
            paymentConnectionId,
            provider,
            cancellationToken);

        if (resolved is null || !string.Equals(provider, resolved.Provider, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Refund {refundId} belongs to the '{provider}' gateway (connection {paymentConnectionId?.ToString() ?? "platform"}), which is unavailable.");
        }

        if (!resolved.Gateway.SupportsRefunds)
        {
            await NotifyManualRefundAsync(context, paymentId, transactionReference, amount, currency, refundId, cancellationToken);
            return;
        }

        await resolved.Gateway.RefundAsync(transactionReference, amount, currency, refundId, cancellationToken);
    }

    private static async Task NotifyManualRefundAsync(
        RefundContext context,
        Guid paymentId,
        string transactionReference,
        decimal amount,
        string currency,
        Guid refundId,
        CancellationToken cancellationToken)
    {
        Payment? payment = await context.PaymentRepository.GetAsync(paymentId, cancellationToken);
        if (payment is null)
        {
            throw new InvalidOperationException($"Manual refund {refundId}: payment {paymentId} is missing.");
        }

        CustomerReplica? customer = await context.CustomerReplicaStore.GetAsync(payment.CustomerId, cancellationToken);
        SellerSnapshot? seller = await context.SellerStore.GetAsync(payment.OrganizationId, cancellationToken);
        string receipt = ReceiptFormatting.ReceiptNumber(payment.CreatedAtUtc, payment.OrderId);
        string money = string.Create(CultureInfo.InvariantCulture, $"{amount:0.##} {currency}");
        string buyer = customer is null ? "the buyer" : $"{customer.FirstName} {customer.LastName} <{customer.Email}>";

        if (seller is not null && !string.IsNullOrWhiteSpace(seller.BillingEmail))
        {
            await context.EmailSender.SendAsync(
                new EmailMessage(
                    seller.BillingEmail,
                    $"Manual refund required: {money} for order {receipt}",
                    $"Order {receipt} was refunded in Evently, but it was paid by bank transfer (reference {transactionReference}), " +
                    $"which the gateway cannot reverse. As the seller of record, transfer {money} back to {buyer}. Refund id: {refundId}."),
                cancellationToken);
        }

        if (customer is not null)
        {
            string sellerName = seller is null ? "the organizer" : $"{seller.LegalName} ({seller.BillingEmail})";
            await context.EmailSender.SendAsync(
                new EmailMessage(
                    customer.Email,
                    $"Your refund for order {receipt}",
                    $"Your order {receipt} has been refunded ({money}). You paid by bank transfer, so the refund is sent to you by " +
                    $"bank transfer from the seller, {sellerName}. Contact them if it hasn't arrived within 7 days."),
                cancellationToken);
        }
    }
}
