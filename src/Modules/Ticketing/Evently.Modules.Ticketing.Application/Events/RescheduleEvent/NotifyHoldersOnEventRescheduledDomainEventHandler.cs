using System.Globalization;
using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Modules.Ticketing.Application.Tickets.Transfers;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Application.Events.RescheduleEvent;

/// <summary>Tells ticket holders the new date, and buyers that they may give the tickets back when it moved by enough.</summary>
internal sealed class NotifyHoldersOnEventRescheduledDomainEventHandler(
    IEventRepository eventRepository,
    ITicketRepository ticketRepository,
    IOrderRepository orderRepository,
    ICustomerRepository customerRepository,
    IEmailSender emailSender,
    IOptions<TransferOptions> options,
    ILogger<NotifyHoldersOnEventRescheduledDomainEventHandler> logger)
    : DomainEventHandler<EventRescheduledDomainEvent>
{
    public override async Task Handle(EventRescheduledDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        Event? @event = await eventRepository.GetAsync(domainEvent.EventId, cancellationToken);
        if (@event is not { WillNotHappen: false })
        {
            return;
        }

        var tickets = (await ticketRepository.GetForEventAsync(@event, cancellationToken)).Where(t => !t.Archived).ToList();
        HashSet<Guid> buyers = [.. (await orderRepository.GetPaidForEventAsync(@event.Id, cancellationToken)).Select(o => o.CustomerId)];
        string when = @event.StartAtUtc.ToString("dddd, d MMMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture);
        foreach (Guid customerId in tickets.Select(t => t.CustomerId).Union(buyers))
        {
            if (await customerRepository.GetAsync(customerId, cancellationToken) is not { } customer)
            {
                continue;
            }

            string refund = domainEvent.OpensRefunds && buyers.Contains(customerId) && @event.RefundWindowUntilUtc is { } until
                ? $"\n\nThe new date doesn't suit you? Give your tickets back by {until.ToString("d MMMM yyyy, HH:mm 'UTC'", CultureInfo.InvariantCulture)} and get your money back, whatever the event's refund policy says: {options.Value.StorefrontUrl.TrimEnd('/')}/orders"
                : string.Empty;
            await SendAsync(
                new EmailMessage(
                    customer.Email,
                    $"New date for {@event.Title}",
                    $"{@event.Title} now starts on {when}. Your tickets stay valid for the new date.{refund}"),
                @event.Id,
                cancellationToken);
        }
    }

    private async Task SendAsync(EmailMessage message, Guid eventId, CancellationToken cancellationToken)
    {
        try
        {
            await emailSender.SendAsync(message, cancellationToken);
        }
#pragma warning disable CA1031 // One mailbox that fails must not make everybody else get the notice again.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            logger.LogError(exception, "A reschedule notice for event {EventId} could not be sent", eventId);
        }
    }
}
