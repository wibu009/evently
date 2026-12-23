using System.Globalization;
using Evently.Common.Application.Email;
using Evently.Modules.Payments.Application.Abstractions.Customers;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Domain.Customers;
using Evently.Modules.Payments.Domain.Payments;

namespace Evently.Modules.Payments.Application.Payments.RefundPayment;

/// <summary>What seller and buyer are told when the gateway cannot return the money itself.</summary>
public sealed class RefundEmails(ICustomerReplicaStore customerReplicaStore, ISellerStore sellerStore, IEmailSender emailSender)
{
    public async Task SellerMustPayAsync(Payment payment, PaymentRefund refund, bool reminder, CancellationToken cancellationToken)
    {
        CustomerReplica? customer = await customerReplicaStore.GetAsync(payment.CustomerId, cancellationToken);
        SellerSnapshot? seller = await sellerStore.GetAsync(payment.OrganizationId, cancellationToken);
        string receipt = ReceiptFormatting.ReceiptNumber(payment.CreatedAtUtc, payment.OrderId);
        string money = Money(refund);
        string buyer = customer is null ? "the buyer" : $"{customer.FirstName} {customer.LastName} <{customer.Email}>";

        if (seller is not null && !string.IsNullOrWhiteSpace(seller.BillingEmail))
        {
            await emailSender.SendAsync(
                new EmailMessage(
                    seller.BillingEmail,
                    $"{(reminder ? "Reminder: manual" : "Manual")} refund required: {money} for order {receipt}",
                    $"Order {receipt} was refunded in Evently, but the payment gateway cannot return the money " +
                    $"({refund.FailureReason ?? "no reason given"}; payment reference {payment.TransactionReference}). As the seller of record, " +
                    $"transfer {money} to {buyer}, then confirm it in Studio under Sales. Refund id: {refund.Id}."),
                cancellationToken);
        }

        if (customer is not null && !reminder)
        {
            string sellerName = seller is null ? "the organizer" : $"{seller.LegalName} ({seller.BillingEmail})";
            await emailSender.SendAsync(
                new EmailMessage(
                    customer.Email,
                    $"Your refund for order {receipt}",
                    $"You are getting {money} back for order {receipt}. It cannot be returned to the payment method you used, so the " +
                    $"seller, {sellerName}, sends it to you directly. Contact them if it hasn't arrived within 7 days."),
                cancellationToken);
        }
    }

    public async Task SellerPaidAsync(Payment payment, PaymentRefund refund, CancellationToken cancellationToken)
    {
        if (await customerReplicaStore.GetAsync(payment.CustomerId, cancellationToken) is not { } customer)
        {
            return;
        }

        string receipt = ReceiptFormatting.ReceiptNumber(payment.CreatedAtUtc, payment.OrderId);
        await emailSender.SendAsync(
            new EmailMessage(
                customer.Email,
                $"The seller sent your refund for order {receipt}",
                $"The seller of order {receipt} confirmed having paid you {Money(refund)}. If it doesn't arrive, answer to the seller or " +
                "contact Evently with this order number."),
            cancellationToken);
    }

    public async Task DisputeOpenedAsync(Payment payment, CancellationToken cancellationToken)
    {
        SellerSnapshot? seller = await sellerStore.GetAsync(payment.OrganizationId, cancellationToken);
        if (seller is null || string.IsNullOrWhiteSpace(seller.BillingEmail))
        {
            return;
        }

        string receipt = ReceiptFormatting.ReceiptNumber(payment.CreatedAtUtc, payment.OrderId);
        await emailSender.SendAsync(
            new EmailMessage(
                seller.BillingEmail,
                $"A buyer disputed the payment of order {receipt}",
                $"The buyer's bank opened a dispute about order {receipt} (payment reference {payment.TransactionReference}). Answer it in " +
                "your payment gateway's dashboard before its deadline. Don't send the money back another way: if the bank decides for the " +
                "buyer, it takes the amount itself, so Evently keeps refunds of this order on hold until then."),
            cancellationToken);
    }

    private static string Money(PaymentRefund refund) =>
        string.Create(CultureInfo.InvariantCulture, $"{refund.Amount:0.##} {refund.Currency}");
}
