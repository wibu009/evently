using Evently.Common.Application.Clock;
using Evently.Common.Application.Email;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.Application.Statements;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.Tickets;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Evently.Modules.Ticketing.Application.Events.TakeDownEvent;

public sealed record TakeDownEventCommand(Guid EventId, string? PublicNotice) : ICommand;

/// <summary>
/// A listing removed by Evently (notice-and-takedown). Sales stop, checkouts in progress are closed, paid orders are
/// refunded through the gateway that took the money (or handed to the seller when it can't refund), and buyers are
/// told once. Redelivery of the integration event repeats the money steps (idempotent) but not the emails.
/// </summary>
internal sealed class TakeDownEventCommandHandler(
    IEventRepository eventRepository,
    ITicketTransferRepository transferRepository,
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    ICustomerRepository customerRepository,
    ISellerStore sellerStore,
    IEmailSender emailSender,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork,
    ISender sender,
    ILogger<TakeDownEventCommandHandler> logger)
    : ICommandHandler<TakeDownEventCommand>
{
    private const string TakedownReason = "The event was removed from Evently.";

    public async Task<Result> Handle(TakeDownEventCommand request, CancellationToken cancellationToken)
    {
        Event? @event = await eventRepository.GetAsync(request.EventId, cancellationToken);
        if (@event is null)
        {
            return Result.Failure(EventErrors.NotFound(request.EventId));
        }

        bool firstTime = @event.TakeDown(request.PublicNotice);

        DateTime utcNow = dateTimeProvider.UtcNow;
        IReadOnlyList<TicketTransfer> pendingTransfers = await transferRepository.GetPendingForEventAsync(@event.Id, cancellationToken);
        foreach (TicketTransfer transfer in pendingTransfers)
        {
            transfer.Cancel(utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Close checkouts first so nobody can pay for a removed listing; a payment that already went through is
        // recorded as paid and refunded below.
        IReadOnlyList<Order> pendingOrders = await orderRepository.GetPendingForEventAsync(@event.Id, cancellationToken);
        foreach (Order pending in pendingOrders)
        {
            Result<ReleaseOutcome> released = await sender.Send(
                new ReleaseOrderCommand(pending.Id, ReleaseKind.Cancel, TakedownReason),
                cancellationToken);

            if (released.IsFailure)
            {
                // Still processing at the bank: fail so the integration event is redelivered and this runs again.
                return Result.Failure(released.Error);
            }
        }

        IReadOnlyList<Order> refunded = await RefundPaidOrdersAsync(@event, utcNow, cancellationToken);

        if (firstTime)
        {
            await NotifyBuyersAsync(@event, request.PublicNotice, refunded, cancellationToken);
        }

        return Result.Success();
    }

    private async Task<IReadOnlyList<Order>> RefundPaidOrdersAsync(Event @event, DateTime utcNow, CancellationToken cancellationToken)
    {
        List<Order> refunded = [];
        IEnumerable<Payment> payments = await paymentRepository.GetForEventAsync(@event, cancellationToken);
        foreach (Payment payment in payments)
        {
            if (payment.RefundableAmount <= decimal.Zero || payment.Refund(payment.RefundableAmount, utcNow).IsFailure)
            {
                continue;
            }

            if (await orderRepository.GetAsync(payment.OrderId, cancellationToken) is { } order)
            {
                if (payment.IsFullyRefunded)
                {
                    _ = order.Refund();
                }

                refunded.Add(order);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return refunded;
    }

    private async Task NotifyBuyersAsync(Event @event, string? publicNotice, IReadOnlyList<Order> refunded, CancellationToken cancellationToken)
    {
        SellerSnapshot? seller = await sellerStore.GetAsync(@event.OrganizationId, cancellationToken);
        string sellerInfo = seller is null ? "the event organizer" : $"{seller.LegalName} ({seller.BillingEmail})";

        HashSet<Guid> notified = [];
        foreach (Order order in refunded)
        {
            if (!notified.Add(order.CustomerId) ||
                await customerRepository.GetAsync(order.CustomerId, cancellationToken) is not { } customer ||
                string.IsNullOrWhiteSpace(customer.Email))
            {
                continue;
            }

            string receiptNo = GetOrderReceiptQueryHandler.ReceiptNumber(order.CreatedAtUtc, order.Id);
            string body =
                $"Evently removed '{@event.Title}' for policy or legal compliance reasons ({publicNotice ?? "compliance review"}). " +
                $"Your order {receiptNo}, sold by {sellerInfo} as the seller of record, has been refunded to your original payment " +
                "method. Bank transfer payments are refunded by the seller directly; you will get a separate email about it.";

            try
            {
                await emailSender.SendAsync(
                    new EmailMessage(customer.Email, $"Important notice about {@event.Title}", body),
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One bad mailbox must not stop the others; this notice is sent once, not retried.
                logger.LogWarning(exception, "Takedown notice for event {EventId} to customer {CustomerId} failed", @event.Id, customer.Id);
            }
        }
    }
}
