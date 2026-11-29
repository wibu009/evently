using System.Globalization;
using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Tickets.Transfers.Notifications;

/// <summary>Both people hear about every step, so a hijacked account cannot move a ticket silently.</summary>
internal sealed class TicketTransferOfferedNotificationHandler(
    ITicketTransferRepository transferRepository,
    ICustomerRepository customerRepository,
    IEventRepository eventRepository,
    IEmailSender emailSender,
    IOptions<TransferOptions> options)
    : DomainEventHandler<TicketTransferOfferedDomainEvent>
{
    public override async Task Handle(TicketTransferOfferedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        TicketTransfer? transfer = await transferRepository.GetAsync(domainEvent.TransferId, cancellationToken);
        if (transfer is null)
        {
            return;
        }

        Customer? holder = await customerRepository.GetAsync(transfer.FromCustomerId, cancellationToken);
        Event? @event = await eventRepository.GetAsync(transfer.EventId, cancellationToken);
        string title = @event?.Title ?? "your event";
        string link = $"{options.Value.StorefrontUrl.TrimEnd('/')}/transfers";
        string expires = transfer.ExpiresAtUtc.ToString("f", CultureInfo.InvariantCulture);

        await emailSender.SendAsync(new EmailMessage(
            transfer.RecipientEmail,
            $"{holder?.FirstName ?? "Someone"} sent you a ticket for {title}",
            $"""
             {holder?.FirstName} {holder?.LastName} wants to give you their ticket for {title}.
             {(transfer.Message is null ? string.Empty : $"Message: \"{transfer.Message}\"\n")}
             Sign in with this email address and accept it before {expires} UTC:
             {link}

             Not expecting this? Just ignore it. Nothing happens until you accept.
             """), cancellationToken);

        if (holder is not null)
        {
            await emailSender.SendAsync(new EmailMessage(
                holder.Email,
                $"You offered your ticket for {title}",
                $"""
                 You offered your ticket for {title} to {transfer.RecipientEmail}.
                 It stays yours and keeps working until they accept.

                 Wasn't you? Cancel the transfer now and change your password:
                 {link}
                 """), cancellationToken);
        }
    }
}

internal sealed class TicketTransferClosedNotificationHandler(
    ITicketTransferRepository transferRepository,
    ICustomerRepository customerRepository,
    IEventRepository eventRepository,
    IEmailSender emailSender,
    IOptions<TransferOptions> options)
    : DomainEventHandler<TicketTransferClosedDomainEvent>
{
    public override async Task Handle(TicketTransferClosedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        TicketTransfer? transfer = await transferRepository.GetAsync(domainEvent.TransferId, cancellationToken);
        if (transfer is null)
        {
            return;
        }

        Customer? holder = await customerRepository.GetAsync(transfer.FromCustomerId, cancellationToken);
        Event? @event = await eventRepository.GetAsync(transfer.EventId, cancellationToken);
        string title = @event?.Title ?? "your event";
        string link = $"{options.Value.StorefrontUrl.TrimEnd('/')}/tickets";

        (string holderSubject, string holderBody, string? recipientSubject, string? recipientBody) = domainEvent.Status switch
        {
            TicketTransferStatus.Accepted => (
                $"{transfer.RecipientEmail} accepted your ticket for {title}",
                "The ticket now belongs to them and your old QR code no longer works.",
                $"Your ticket for {title} is ready",
                $"The ticket is now yours, with a fresh QR code: {link}"),
            TicketTransferStatus.Declined => ($"Your ticket transfer for {title} was declined", "The ticket is still yours.", null, null),
            TicketTransferStatus.Canceled => (
                $"You canceled the transfer of your ticket for {title}",
                "The ticket is still yours.",
                $"The ticket for {title} is no longer offered to you",
                "The sender canceled the transfer."),
            _ => ($"Your ticket transfer for {title} expired", "Nobody accepted it in time. The ticket is still yours.", null, null)
        };

        if (holder is not null)
        {
            await emailSender.SendAsync(new EmailMessage(holder.Email, holderSubject, holderBody), cancellationToken);
        }

        if (recipientSubject is not null)
        {
            await emailSender.SendAsync(new EmailMessage(transfer.RecipientEmail, recipientSubject, recipientBody!), cancellationToken);
        }
    }
}
