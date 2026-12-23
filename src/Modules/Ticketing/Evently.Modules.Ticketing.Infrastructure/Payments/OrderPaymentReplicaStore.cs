using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Ticketing.Infrastructure.Payments;

internal sealed class OrderPaymentReplicaStore(
    TicketingDbContext context,
    IDbConnectionFactory dbConnectionFactory) : IOrderPaymentReplicaStore
{
    public async Task UpsertPendingAsync(
        Guid paymentId,
        Guid orderId,
        string provider,
        Guid? paymentConnectionId,
        decimal amount,
        decimal? platformFeeCollected,
        string currency,
        DateTime createdAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ticketing.payments (
                id, order_id, provider, payment_connection_id, amount, platform_fee_collected,
                currency, status, amount_refunded, failed_attempts, created_at_utc)
            VALUES (
                @PaymentId, @OrderId, @Provider, @PaymentConnectionId, @Amount, @PlatformFeeCollected,
                @Currency, 0, 0, 0, @CreatedAtUtc)
            ON CONFLICT (id) DO NOTHING
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                PaymentId = paymentId,
                OrderId = orderId,
                Provider = provider,
                PaymentConnectionId = paymentConnectionId,
                Amount = amount,
                PlatformFeeCollected = platformFeeCollected,
                Currency = currency,
                CreatedAtUtc = createdAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task MarkSucceededAsync(
        Guid paymentId,
        Guid orderId,
        string provider,
        Guid? paymentConnectionId,
        string transactionReference,
        decimal amount,
        decimal? platformFeeCollected,
        string currency,
        DateTime paidAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ticketing.payments (
                id, order_id, provider, payment_connection_id, transaction_reference,
                amount, platform_fee_collected, currency, status, amount_refunded, failed_attempts,
                created_at_utc, paid_at_utc)
            VALUES (
                @PaymentId, @OrderId, @Provider, @PaymentConnectionId, @TransactionReference,
                @Amount, @PlatformFeeCollected, @Currency, 1, 0, 0,
                @PaidAtUtc, @PaidAtUtc)
            ON CONFLICT (id) DO UPDATE
            SET provider = EXCLUDED.provider,
                payment_connection_id = EXCLUDED.payment_connection_id,
                transaction_reference = EXCLUDED.transaction_reference,
                amount = EXCLUDED.amount,
                platform_fee_collected = EXCLUDED.platform_fee_collected,
                currency = EXCLUDED.currency,
                status = 1,
                paid_at_utc = EXCLUDED.paid_at_utc,
                failure_reason = NULL
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                PaymentId = paymentId,
                OrderId = orderId,
                Provider = provider,
                PaymentConnectionId = paymentConnectionId,
                TransactionReference = transactionReference,
                Amount = amount,
                PlatformFeeCollected = platformFeeCollected,
                Currency = currency,
                PaidAtUtc = paidAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task RecordAttemptFailedAsync(
        Guid paymentId,
        Guid orderId,
        string failureReason,
        int failedAttempts,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE ticketing.payments
            SET failure_reason = @FailureReason,
                failed_attempts = GREATEST(failed_attempts, @FailedAttempts)
            WHERE id = @PaymentId AND order_id = @OrderId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                PaymentId = paymentId,
                OrderId = orderId,
                FailureReason = failureReason,
                FailedAttempts = failedAttempts
            },
            cancellationToken: cancellationToken));
    }

    public async Task ApplyRefundAsync(
        Guid paymentId,
        Guid orderId,
        decimal totalAmountRefunded,
        bool isFullyRefunded,
        DateTime refundedAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE ticketing.payments
            SET amount_refunded = GREATEST(COALESCE(amount_refunded, 0), @TotalAmountRefunded),
                refunded_at_utc = CASE WHEN @IsFullyRefunded THEN COALESCE(refunded_at_utc, @RefundedAtUtc) ELSE refunded_at_utc END
            WHERE id = @PaymentId AND order_id = @OrderId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                PaymentId = paymentId,
                OrderId = orderId,
                TotalAmountRefunded = totalAmountRefunded,
                IsFullyRefunded = isFullyRefunded,
                RefundedAtUtc = refundedAtUtc
            },
            cancellationToken: cancellationToken));
    }

    public async Task ApplyDisputeAsync(Guid paymentId, bool isOpen, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE ticketing.payments SET dispute_open = @IsOpen WHERE id = @PaymentId";

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { PaymentId = paymentId, IsOpen = isOpen },
            cancellationToken: cancellationToken));
    }

    public async Task MarkCanceledAsync(
        Guid paymentId,
        Guid orderId,
        DateTime canceledAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE ticketing.payments
            SET status = CASE WHEN status = 0 THEN 3 ELSE status END,
                canceled_at_utc = CASE WHEN status = 0 THEN @CanceledAtUtc ELSE canceled_at_utc END
            WHERE id = @PaymentId AND order_id = @OrderId
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { PaymentId = paymentId, OrderId = orderId, CanceledAtUtc = canceledAtUtc },
            cancellationToken: cancellationToken));
    }

    public Task<OrderPaymentReplica?> GetAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        context.Payments.AsNoTracking().SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken);

    public Task<OrderPaymentReplica?> GetForOrderAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        context.Payments.AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .OrderBy(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderPaymentReplica>> GetForEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await (
            from order in context.Orders
            join payment in context.Payments on order.Id equals payment.OrderId
            join orderItem in context.OrderItems on order.Id equals orderItem.OrderId
            join ticketType in context.TicketTypes on orderItem.TicketTypeId equals ticketType.Id
            where ticketType.EventId == eventId
            select payment)
            .AsNoTracking()
            .Distinct()
            .ToListAsync(cancellationToken);
}
