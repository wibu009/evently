using System.Data.Common;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Domain.Orders;

namespace Evently.Modules.Ticketing.Application.Refunds.GetOrderRefunds;

/// <summary>One order as the organizer sees it when giving money back.</summary>
public sealed record GetOrderRefundsQuery(Guid ActorId, Guid OrganizationId, Guid OrderId) : IQuery<OrderRefundsResponse>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ViewSales;
}

public sealed record OrderRefundsResponse(
    Guid OrderId,
    Guid? PaymentId,
    string Currency,
    decimal Paid,
    decimal Refundable,
    bool DisputeOpen,
    bool TicketsIssued,
    IReadOnlyList<OrderRefundsTicket> Tickets,
    IReadOnlyList<RefundHistoryItem> History);

public sealed record OrderRefundsTicket(
    Guid TicketId,
    string TicketType,
    string EventTitle,
    decimal Amount,
    bool Returned,
    bool Used,
    bool Transferred);

internal sealed class GetOrderRefundsQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetOrderRefundsQuery, OrderRefundsResponse>
{
    public async Task<Result<OrderRefundsResponse>> Handle(GetOrderRefundsQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        RefundOrderRow? order = await RefundQueries.GetOrderAsync(connection, request.OrderId, cancellationToken);
        if (order is null || order.OrganizationId != request.OrganizationId)
        {
            return Result.Failure<OrderRefundsResponse>(OrderErrors.NotFound(request.OrderId));
        }

        List<RefundTicketRow> tickets = await RefundQueries.GetTicketsAsync(connection, order.Id, cancellationToken);
        Dictionary<Guid, decimal> shares = await RefundQueries.GetSharesAsync(connection, order, tickets, cancellationToken);

        return new OrderRefundsResponse(
            order.Id,
            order.PaymentId,
            order.Currency,
            order.NetPrice,
            order.Refundable,
            order.DisputeOpen,
            order.TicketsIssued,
            [.. tickets.Select(t => new OrderRefundsTicket(
                t.Id,
                t.TicketTypeName,
                t.EventTitle,
                shares.GetValueOrDefault(t.Id),
                t.Archived,
                t.UsedAtUtc is not null,
                t.Transferred))],
            await RefundQueries.GetHistoryAsync(connection, order.Id, cancellationToken));
    }
}
