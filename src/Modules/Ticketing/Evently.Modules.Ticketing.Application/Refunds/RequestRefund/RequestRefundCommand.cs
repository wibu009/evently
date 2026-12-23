using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Tickets;
using FluentValidation;

namespace Evently.Modules.Ticketing.Application.Refunds.RequestRefund;

/// <summary>
/// A buyer gives tickets back. What the event's policy promises happens at once; otherwise the organizer is asked.
/// </summary>
/// <param name="TicketIds">The tickets, or null for all that are left.</param>
public sealed record RequestRefundCommand(Guid OrderId, Guid CustomerId, IReadOnlyCollection<Guid>? TicketIds, string? Reason)
    : ICommand<RefundResponse>;

/// <param name="Status">An <see cref="OrderRefundStatus"/>: Requested when the organizer has to answer first.</param>
public sealed record RefundResponse(Guid Id, string Status, decimal Amount, string Currency);

internal sealed class RequestRefundCommandValidator : AbstractValidator<RequestRefundCommand>
{
    public RequestRefundCommandValidator()
    {
        RuleFor(c => c.OrderId).NotEmpty();
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.TicketIds).Must(RefundSelection.IsValid).WithMessage(RefundSelection.Message).When(c => c.TicketIds is not null);
        RuleFor(c => c.Reason).MaximumLength(OrderRefund.MaxTextLength);
    }
}

internal sealed class RequestRefundCommandHandler(
    OrderRefunder refunder,
    IOrderRefundRepository refundRepository,
    IEventRepository eventRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : ICommandHandler<RequestRefundCommand, RefundResponse>
{
    public async Task<Result<RefundResponse>> Handle(RequestRefundCommand request, CancellationToken cancellationToken)
    {
        await using DbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        RefundableOrder? current = await refunder.LockAsync(request.OrderId, cancellationToken);
        if (current is null || current.Order.CustomerId != request.CustomerId)
        {
            return Result.Failure<RefundResponse>(OrderErrors.NotFound(request.OrderId));
        }

        Result<IReadOnlyList<Ticket>> selected = RefundSelection.Pick(current, request.TicketIds);
        if (selected.IsFailure)
        {
            return Result.Failure<RefundResponse>(selected.Error);
        }

        if (current.OpenRequest is not null)
        {
            return Result.Failure<RefundResponse>(OrderRefundErrors.RequestPending);
        }

        Result<BuyerRefundDecision> decision = await DecideAsync(current, selected.Value, cancellationToken);
        if (decision.IsFailure)
        {
            return Result.Failure<RefundResponse>(decision.Error);
        }

        OrderRefund refund;
        if (decision.Value == BuyerRefundDecision.Automatic)
        {
            Result<OrderRefund> started = await refunder.GiveBackAsync(
                current, selected.Value, OrderRefundOrigin.Buyer, null, request.Reason, null, cancellationToken);
            if (started.IsFailure)
            {
                return Result.Failure<RefundResponse>(started.Error);
            }

            refund = started.Value;
        }
        else
        {
            if (current.Refunds.Count(r => r.Status == OrderRefundStatus.Declined) >= OrderRefund.MaxDeclinedRequests)
            {
                return Result.Failure<RefundResponse>(OrderRefundErrors.DeclinedTooOften);
            }

            IReadOnlyList<TicketShare> shares = current.SharesOf(selected.Value);
            decimal amount = decimal.Min(shares.Sum(s => s.Amount), current.Refundable);
            refund = OrderRefund.Request(current.Order, shares, amount, request.Reason, dateTimeProvider.UtcNow);
            refundRepository.Insert(refund);
        }

        await refunder.CommitAsync(transaction, cancellationToken);
        _ = await refunder.HandOverAsync(refund, cancellationToken);

        return new RefundResponse(refund.Id, refund.Status.ToString(), refund.Amount, refund.Currency);
    }

    /// <summary>One ticket the organizer has to decide on makes the whole selection a request: one answer, one refund.</summary>
    private async Task<Result<BuyerRefundDecision>> DecideAsync(RefundableOrder current, IReadOnlyList<Ticket> tickets, CancellationToken cancellationToken)
    {
        BuyerRefundDecision overall = BuyerRefundDecision.Automatic;
        var shares = current.SharesOf(tickets).ToDictionary(s => s.TicketId, s => s.Amount);
        foreach (Ticket ticket in tickets)
        {
            Event? @event = await eventRepository.GetAsync(ticket.EventId, cancellationToken);
            if (@event is null)
            {
                return Result.Failure<BuyerRefundDecision>(EventErrors.NotFound(ticket.EventId));
            }

            (BuyerRefundDecision decision, Error? why) = BuyerRefundRules.Decide(
                new BuyerRefundContext(
                    shares.GetValueOrDefault(ticket.Id),
                    ticket.UsedAtUtc is not null,
                    ticket.CustomerId != current.Order.CustomerId,
                    current.Order.CreatedAtUtc,
                    @event.RefundPolicy,
                    @event.StartAtUtc,
                    @event.EndAtUtc,
                    @event.RescheduledAtUtc,
                    @event.RefundWindowUntilUtc),
                dateTimeProvider.UtcNow);
            if (decision == BuyerRefundDecision.No)
            {
                return Result.Failure<BuyerRefundDecision>(why!);
            }

            overall = decision > overall ? decision : overall;
        }

        return overall;
    }
}
