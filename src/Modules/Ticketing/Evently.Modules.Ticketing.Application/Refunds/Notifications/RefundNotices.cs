using System.Globalization;
using Evently.Common.Application.Email;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Statements;
using Evently.Modules.Ticketing.Application.Tickets.Transfers;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Refunds.Notifications;

/// <summary>What buyers, ticket holders and sellers are told about a refund. When the seller has to pay, Payments writes to both.</summary>
public sealed class RefundNotices(
    IOrderRepository orderRepository,
    IOrderRefundRepository refundRepository,
    ITicketRepository ticketRepository,
    IEventRepository eventRepository,
    ICustomerRepository customerRepository,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IOptions<TransferOptions> options)
{
    public async Task RequestedAsync(Guid refundId, CancellationToken cancellationToken)
    {
        if (await LoadAsync(refundId, cancellationToken) is not { Seller.BillingEmail.Length: > 0 } about)
        {
            return;
        }

        await emailSender.SendAsync(
            new EmailMessage(
                about.Seller.BillingEmail,
                $"Refund request for {about.EventTitle}",
                $"""
                 A buyer asks for {Money(about.Refund)} back for {Tickets(about.Refund)} of order {about.Receipt} ({about.EventTitle}).
                 {(about.Refund.Reason is null ? string.Empty : $"Their reason: \"{about.Refund.Reason}\"\n")}
                 Answer the request in Studio under Sales. Until you do, the tickets stay valid.
                 """),
            cancellationToken);
    }

    public async Task DeclinedAsync(Guid refundId, CancellationToken cancellationToken)
    {
        if (await LoadAsync(refundId, cancellationToken) is not { } about)
        {
            return;
        }

        await emailSender.SendAsync(
            new EmailMessage(
                about.Buyer.Email,
                $"Your refund request for {about.EventTitle}",
                $"""
                 The organizer declined your refund request for order {about.Receipt} ({about.EventTitle}).
                 Their answer: "{about.Refund.DecisionNote}"

                 Your tickets are still valid. Questions? Write to {about.SellerContact}.
                 """),
            cancellationToken);
    }

    public async Task StartedAsync(Guid refundId, CancellationToken cancellationToken)
    {
        if (await LoadAsync(refundId, cancellationToken) is not { } about)
        {
            return;
        }

        if (about.Refund.Origin is OrderRefundOrigin.EventCanceled or OrderRefundOrigin.EventTakenDown)
        {
            string what = about.Refund.Origin == OrderRefundOrigin.EventCanceled
                ? $"{about.EventTitle} was canceled by the organizer."
                : $"Evently removed {about.EventTitle} for policy or legal reasons ({about.TakedownNotice ?? "compliance review"}).";
            string money = about.Refund.Amount > decimal.Zero
                ? $"You get {Money(about.Refund)} back. You don't have to do anything; we write again when the money is on its way."
                : "There is nothing left to pay back for them.";
            await emailSender.SendAsync(
                new EmailMessage(
                    about.Buyer.Email,
                    $"Important notice about {about.EventTitle}",
                    $"""
                     {what} Your tickets of order {about.Receipt} are no longer valid.
                     {money}

                     The seller of record is {about.SellerContact}.
                     """),
                cancellationToken);
        }

        await TellOtherHoldersAsync(about, cancellationToken);
    }

    public async Task CompletedAsync(Guid refundId, CancellationToken cancellationToken)
    {
        // A canceled free ticket was already announced, and nobody waits for money.
        if (await LoadAsync(refundId, cancellationToken) is not { } about ||
            (about.Refund.Amount == decimal.Zero && about.Refund.Origin is OrderRefundOrigin.EventCanceled or OrderRefundOrigin.EventTakenDown) ||
            about.Refund.Origin == OrderRefundOrigin.Dispute)
        {
            return;
        }

        string tickets = about.Refund.Tickets.Any(t => t.Returned)
            ? $"\n{Tickets(about.Refund)} of this order can no longer be used."
            : string.Empty;
        string money = about.Refund.Amount > decimal.Zero
            ? $"{Money(about.Refund)} is on its way back to the payment method you used for order {about.Receipt} ({about.EventTitle}). Banks usually need 5 to 10 days."
            : $"You gave back {Tickets(about.Refund)} of order {about.Receipt} ({about.EventTitle}).";
        await emailSender.SendAsync(
            new EmailMessage(
                about.Buyer.Email,
                about.Refund.Amount > decimal.Zero ? $"Your refund of {Money(about.Refund)}" : $"Tickets returned: {about.EventTitle}",
                $"""
                 {money}{tickets}

                 See the order: {options.Value.StorefrontUrl.TrimEnd('/')}/orders/{about.Refund.OrderId}
                 """),
            cancellationToken);
    }

    /// <summary>The money goes to the buyer, but whoever holds the ticket now has to know that it stopped working.</summary>
    private async Task TellOtherHoldersAsync(About about, CancellationToken cancellationToken)
    {
        HashSet<Guid> returned = [.. about.Refund.Tickets.Where(t => t.Returned).Select(t => t.TicketId)];
        IEnumerable<Guid> holders = (await ticketRepository.GetForOrderAsync(about.Refund.OrderId, cancellationToken))
            .Where(t => returned.Contains(t.Id) && t.CustomerId != about.Buyer.Id)
            .Select(t => t.CustomerId)
            .Distinct();
        foreach (Guid holderId in holders)
        {
            if (await customerRepository.GetAsync(holderId, cancellationToken) is { } holder)
            {
                await emailSender.SendAsync(
                    new EmailMessage(
                        holder.Email,
                        $"Your ticket for {about.EventTitle} is no longer valid",
                        $"The ticket for {about.EventTitle} that {about.Buyer.FirstName} gave you was refunded to them and can no longer be used."),
                    cancellationToken);
            }
        }
    }

    private async Task<About?> LoadAsync(Guid refundId, CancellationToken cancellationToken)
    {
        if (await refundRepository.GetAsync(refundId, cancellationToken) is not { } refund ||
            await orderRepository.GetAsync(refund.OrderId, cancellationToken) is not { } order ||
            await customerRepository.GetAsync(refund.CustomerId, cancellationToken) is not { } buyer)
        {
            return null;
        }

        HashSet<Guid> concerned = [.. refund.Tickets.Select(t => t.TicketId)];
        List<Ticket> tickets = [.. await ticketRepository.GetForOrderAsync(refund.OrderId, cancellationToken)];
        Guid? eventId = (tickets.Find(t => concerned.Contains(t.Id)) ?? tickets.FirstOrDefault())?.EventId;
        Event? @event = eventId is null ? null : await eventRepository.GetAsync(eventId.Value, cancellationToken);
        SellerSnapshot? seller = await sellerStore.GetAsync(refund.OrganizationId, cancellationToken);

        return new About(
            refund,
            buyer,
            seller,
            @event?.Title ?? "your event",
            @event?.TakedownNotice,
            GetOrderReceiptQueryHandler.ReceiptNumber(order.CreatedAtUtc, order.Id));
    }

    private static string Money(OrderRefund refund) => string.Create(CultureInfo.InvariantCulture, $"{refund.Amount:0.##} {refund.Currency}");

    private static string Tickets(OrderRefund refund) => refund.Tickets.Count == 1 ? "1 ticket" : $"{refund.Tickets.Count} tickets";

    private sealed record About(OrderRefund Refund, Customer Buyer, SellerSnapshot? Seller, string EventTitle, string? TakedownNotice, string Receipt)
    {
        public string SellerContact => Seller is null ? "the organizer" : $"{Seller.LegalName} ({Seller.BillingEmail})";
    }
}
