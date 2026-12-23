using System.Data.Common;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Refunds;

namespace Evently.Modules.Ticketing.Application.Refunds.GetRefundOptions;

/// <summary>What the buyer of an order can give back right now, and what happened to earlier refunds.</summary>
public sealed record GetRefundOptionsQuery(Guid OrderId, Guid CustomerId) : IQuery<RefundOptionsResponse>;

/// <param name="Blocked">The error code that stops every refund at the moment, or null.</param>
/// <param name="SellerContact">Whom to write to, for refunds the seller pays directly and declined requests.</param>
public sealed record RefundOptionsResponse(
    string Currency,
    decimal Refundable,
    string? Blocked,
    IReadOnlyList<RefundOptionTicket> Tickets,
    IReadOnlyList<RefundHistoryItem> History,
    string? SellerName,
    string? SellerContact);

/// <param name="Decision">A <see cref="BuyerRefundDecision"/>.</param>
/// <param name="Why">The error code when the answer is no.</param>
/// <param name="AutomaticUntilUtc">Until when the money comes back without asking, if that moment is still ahead.</param>
public sealed record RefundOptionTicket(
    Guid TicketId,
    string TicketType,
    Guid EventId,
    string EventTitle,
    decimal Amount,
    string Policy,
    string Decision,
    string? Why,
    DateTime? AutomaticUntilUtc);

internal sealed class GetRefundOptionsQueryHandler(IDbConnectionFactory dbConnectionFactory, IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetRefundOptionsQuery, RefundOptionsResponse>
{
    public async Task<Result<RefundOptionsResponse>> Handle(GetRefundOptionsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        RefundOrderRow? order = await RefundQueries.GetOrderAsync(connection, request.OrderId, cancellationToken);
        if (order is null || order.CustomerId != request.CustomerId)
        {
            return Result.Failure<RefundOptionsResponse>(OrderErrors.NotFound(request.OrderId));
        }

        List<RefundTicketRow> tickets = await RefundQueries.GetTicketsAsync(connection, order.Id, cancellationToken);
        Dictionary<Guid, decimal> shares = await RefundQueries.GetSharesAsync(connection, order, tickets, cancellationToken);
        IReadOnlyList<RefundHistoryItem> history = await RefundQueries.GetHistoryAsync(connection, order.Id, cancellationToken);

        DateTime utcNow = dateTimeProvider.UtcNow;
        List<RefundOptionTicket> options = [];
        foreach (RefundTicketRow ticket in tickets.Where(t => !t.Archived))
        {
            BuyerRefundContext context = ticket.ContextFor(shares.GetValueOrDefault(ticket.Id), order.CreatedAtUtc);
            (BuyerRefundDecision decision, Error? why) = BuyerRefundRules.Decide(context, utcNow);
            options.Add(new RefundOptionTicket(
                ticket.Id,
                ticket.TicketTypeName,
                ticket.EventId,
                ticket.EventTitle,
                context.Amount,
                context.Policy.ToString(),
                decision.ToString(),
                why?.Code,
                decision == BuyerRefundDecision.Automatic ? BuyerRefundRules.AutomaticUntilUtc(context, utcNow) : null));
        }

        return new RefundOptionsResponse(
            order.Currency,
            order.Refundable,
            BlockedBy(order, history)?.Code,
            order.Status == (int)OrderStatus.Paid ? options : [],
            history,
            order.SellerName,
            order.SellerEmail);
    }

    private static Error? BlockedBy(RefundOrderRow order, IReadOnlyList<RefundHistoryItem> history) => order switch
    {
        { Status: (int)OrderStatus.Refunded } => OrderErrors.AlreadyRefunded,
        { Status: not (int)OrderStatus.Paid } => OrderErrors.NotPaid,
        { TicketsIssued: false } => OrderRefundErrors.TicketsNotReady,
        { DisputeOpen: true } => OrderRefundErrors.DisputeOpen,
        _ => history.Any(h => h.Status == nameof(OrderRefundStatus.Requested)) ? OrderRefundErrors.RequestPending : null
    };
}
