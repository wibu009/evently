using System.Data.Common;
using Dapper;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.EventBus;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Orders;
using Evently.Modules.Ticketing.Application.Orders.ReleaseOrder;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.IntegrationEvents.Orders.Fulfillment;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Evently.Modules.Ticketing.Infrastructure.Orders;

/// <summary>
/// The saga's clock. Finds pending orders past their payment deadline and tells the order
/// fulfilment saga, which closes them (gateway session first, then stock). Orders placed
/// before the saga existed are released directly.
/// </summary>
[DisallowConcurrentExecution]
internal sealed class ProcessOrderExpirationsJob(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IDateTimeProvider dateTimeProvider,
    IOptions<OrdersOptions> ordersOptions,
    ILogger<ProcessOrderExpirationsJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        IReadOnlyList<DueOrder> dueOrders = await GetDueOrdersAsync(connection);
        if (dueOrders.Count == 0)
        {
            return;
        }

        logger.LogInformation("Ticketing - {Count} order(s) passed their payment deadline", dueOrders.Count);

        using IServiceScope scope = serviceScopeFactory.CreateScope();
        IEventBus eventBus = scope.ServiceProvider.GetRequiredService<IEventBus>();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        foreach (DueOrder order in dueOrders)
        {
            if (order.TrackedBySaga)
            {
                await eventBus.PublishAsync(
                    new OrderPaymentDeadlineReachedIntegrationEvent(Guid.CreateVersion7(), dateTimeProvider.UtcNow, order.Id),
                    cancellationToken);

                continue;
            }

            Result<ReleaseOutcome> result = await sender.Send(
                new ReleaseOrderCommand(order.Id, ReleaseKind.Expire, null),
                cancellationToken);

            if (result.IsFailure)
            {
                logger.LogError("Failed to expire order {OrderId}: {Error}", order.Id, result.Error.Description);
            }
        }
    }

    private async Task<IReadOnlyList<DueOrder>> GetDueOrdersAsync(DbConnection connection)
    {
        // Only orders still waiting for payment: once the saga moved on (Releasing etc.)
        // the deadline has been handled and must not be re-announced every run.
        const string sql =
            $"""
             SELECT
                 o.id AS {nameof(DueOrder.Id)},
                 (f.correlation_id IS NOT NULL) AS {nameof(DueOrder.TrackedBySaga)}
             FROM ticketing.orders o
             LEFT JOIN ticketing.order_fulfillments f ON f.correlation_id = o.id
             WHERE
                 o.status = @PendingStatus AND
                 o.payment_due_utc IS NOT NULL AND
                 o.payment_due_utc < @Now AND
                 (f.correlation_id IS NULL OR f.current_state = 'AwaitingPayment')
             ORDER BY o.payment_due_utc
             LIMIT @BatchSize
             """;

        IEnumerable<DueOrder> orders = await connection.QueryAsync<DueOrder>(
            sql,
            new
            {
                PendingStatus = (int)OrderStatus.Pending,
                Now = dateTimeProvider.UtcNow,
                BatchSize = ordersOptions.Value.ExpirationBatchSize
            });

        return orders.AsList();
    }

    private sealed record DueOrder(Guid Id, bool TrackedBySaga);
}
