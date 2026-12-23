using Bogus;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Ticketing.IntegrationTests.Abstractions;

[Collection(nameof(IntegrationTestCollection))]
#pragma warning disable CA1515
public abstract class BaseIntegrationTest : IDisposable
#pragma warning restore CA1515
{
    protected static readonly Faker Faker = new();
    private readonly IServiceScope _scope;
    protected readonly ISender Sender;
    protected readonly TicketingDbContext DbContext;
    private readonly IOrderPaymentReplicaStore _paymentReplicas;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _scope = factory.Services.CreateScope();
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        DbContext = _scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
        FakePayments = _scope.ServiceProvider.GetRequiredService<FakePaymentsServiceClient>();
        _paymentReplicas = _scope.ServiceProvider.GetRequiredService<IOrderPaymentReplicaStore>();
    }

    internal FakePaymentsServiceClient FakePayments { get; }

    internal T Service<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    protected Task PayOrderAsync(Guid orderId, bool approve = true) =>
        Sender.PayOrderAsync(FakePayments, _paymentReplicas, orderId, approve);

    protected async Task CleanDatabaseAsync()
    {
        await DbContext.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM ticketing.inbox_message_consumers;
            DELETE FROM ticketing.inbox_messages;
            DELETE FROM ticketing.outbox_message_consumers;
            DELETE FROM ticketing.outbox_messages;
            DELETE FROM ticketing.waiting_list_entries;
            DELETE FROM ticketing.promo_codes;
            DELETE FROM ticketing.organization_members;
            DELETE FROM ticketing.organizations;
            DELETE FROM ticketing.audit_log;
            DELETE FROM ticketing.revenue_ledger;
            TRUNCATE ticketing.fee_settlements;
            DELETE FROM ticketing.seller_fee_accounts;
            DELETE FROM ticketing.payment_connections;
            DELETE FROM ticketing.order_refund_tickets;
            DELETE FROM ticketing.order_refunds;
            DELETE FROM ticketing.ticket_transfers;
            DELETE FROM ticketing.events;
            DELETE FROM ticketing.ticket_types;
            DELETE FROM ticketing.customers;
            DELETE FROM ticketing.orders;
            DELETE FROM ticketing.order_items;
            DELETE FROM ticketing.tickets;
            DELETE FROM ticketing.payments;
            DELETE FROM ticketing.order_fulfillments;
            """);
        FakePayments.Clear();
    }

    public void Dispose()
    {
        _scope.Dispose();
    }
}