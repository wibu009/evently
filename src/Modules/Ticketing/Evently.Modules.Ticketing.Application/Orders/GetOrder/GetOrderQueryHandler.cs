using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Domain.Orders;

namespace Evently.Modules.Ticketing.Application.Orders.GetOrder;

internal sealed class GetOrderQueryHandler(
    IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetOrderQuery, OrderResponse>
{
    public async Task<Result<OrderResponse>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        
        const string sql =
            $"""
             SELECT
                 o.id AS {nameof(OrderResponse.Id)},
                 o.customer_id AS {nameof(OrderResponse.CustomerId)},
                 CASE o.status
                     WHEN 0 THEN 'Pending'
                     WHEN 1 THEN 'Paid'
                     WHEN 2 THEN 'Refunded'
                     WHEN 3 THEN 'Canceled'
                     WHEN 4 THEN 'Expired'
                 END AS {nameof(OrderResponse.Status)},
                 o.total_price AS {nameof(OrderResponse.TotalPrice)},
                 o.discount_amount AS {nameof(OrderResponse.DiscountAmount)},
                 o.currency AS {nameof(OrderResponse.Currency)},
                 o.created_at_utc AS {nameof(OrderResponse.CreatedAtUtc)},
                 oi.id AS {nameof(OrderItemResponse.OrderItemId)},
                 oi.order_id AS {nameof(OrderItemResponse.OrderId)},
                 oi.ticket_type_id AS {nameof(OrderItemResponse.TicketTypeId)},
                 oi.quantity AS {nameof(OrderItemResponse.Quantity)},
                 oi.unit_price AS {nameof(OrderItemResponse.UnitPrice)},
                 oi.price AS {nameof(OrderItemResponse.Price)},
                 oi.currency AS {nameof(OrderItemResponse.Currency)}
             FROM ticketing.orders o
             JOIN ticketing.order_items oi ON oi.order_id = o.id
             WHERE o.id = @OrderId AND (@CustomerId::uuid IS NULL OR o.customer_id = @CustomerId) AND (@CustomerId::uuid IS NULL OR o.customer_id = @CustomerId) AND (@CustomerId::uuid IS NULL OR o.customer_id = @CustomerId)
             """;
        
        Dictionary<Guid, OrderResponse> ordersDictionary = [];
        await connection.QueryAsync<OrderResponse, OrderItemResponse, OrderResponse>(
            sql,
            (order, orderItem) =>
            {
                if (ordersDictionary.TryGetValue(order.Id, out OrderResponse? existingEvent))
                {
                    order = existingEvent;
                }
                else
                {
                    ordersDictionary.Add(order.Id, order);
                }

                order.OrderItems.Add(orderItem);

                return order;
            },
            request,
            splitOn: nameof(OrderItemResponse.OrderItemId));
        
        if (!ordersDictionary.TryGetValue(request.OrderId, out OrderResponse? orderResponse))
        {
            return Result.Failure<OrderResponse>(OrderErrors.NotFound(request.OrderId));
        }

        const string fulfillmentSql =
            $"""
             SELECT
                 o.payment_due_utc AS {nameof(FulfillmentRow.PaymentDueUtc)},
                 f.current_state AS {nameof(FulfillmentRow.FulfillmentState)},
                 p.id AS {nameof(FulfillmentRow.PaymentId)},
                 p.provider AS {nameof(FulfillmentRow.Provider)},
                 CASE p.status
                     WHEN 0 THEN 'Pending'
                     WHEN 1 THEN 'Succeeded'
                     WHEN 2 THEN 'Failed'
                     WHEN 3 THEN 'Canceled'
                 END AS {nameof(FulfillmentRow.PaymentStatus)},
                 p.failed_attempts AS {nameof(FulfillmentRow.FailedAttempts)},
                 p.failure_reason AS {nameof(FulfillmentRow.FailureReason)},
                 COALESCE(p.amount_refunded, 0) AS {nameof(FulfillmentRow.AmountRefunded)}
             FROM ticketing.orders o
             LEFT JOIN ticketing.order_fulfillments f ON f.correlation_id = o.id
             LEFT JOIN LATERAL (
                 SELECT * FROM ticketing.payments pp
                 WHERE pp.order_id = o.id
                 ORDER BY pp.created_at_utc
                 LIMIT 1
             ) p ON TRUE
             WHERE o.id = @OrderId
             """;

        FulfillmentRow? fulfillment = await connection.QuerySingleOrDefaultAsync<FulfillmentRow>(
            new CommandDefinition(fulfillmentSql, new { request.OrderId }, cancellationToken: cancellationToken));

        if (fulfillment is not null)
        {
            orderResponse.PaymentDueUtc = fulfillment.PaymentDueUtc;
            orderResponse.FulfillmentState = fulfillment.FulfillmentState;
            orderResponse.Payment = fulfillment.PaymentId is null
                ? null
                : new OrderPaymentSummary
                {
                    PaymentId = fulfillment.PaymentId.Value,
                    Provider = fulfillment.Provider ?? string.Empty,
                    Status = fulfillment.PaymentStatus ?? string.Empty,
                    FailedAttempts = fulfillment.FailedAttempts ?? 0,
                    FailureReason = fulfillment.FailureReason,
                    AmountRefunded = fulfillment.AmountRefunded
                };
        }

        return orderResponse;
    }

    // Dapper materialises this through its constructor (parameters matched by name).
    private sealed record FulfillmentRow(
        DateTime? PaymentDueUtc,
        string? FulfillmentState,
        Guid? PaymentId,
        string? Provider,
        string? PaymentStatus,
        int? FailedAttempts,
        string? FailureReason,
        decimal AmountRefunded);
}
