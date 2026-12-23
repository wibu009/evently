using Bogus;
using Evently.Modules.Payments.Application.Abstractions.Payments;
using Evently.Modules.Payments.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Payments.IntegrationTests.Abstractions;

[Collection(nameof(IntegrationTestCollection))]
#pragma warning disable CA1515
public abstract class BaseIntegrationTest : IDisposable
#pragma warning restore CA1515
{
    protected static readonly Faker Faker = new();
    private readonly IServiceScope _scope;
    protected readonly ISender Sender;
    protected readonly PaymentsDbContext DbContext;
    protected readonly IPaymentSimulator PaymentSimulator;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _scope = factory.Services.CreateScope();
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        DbContext = _scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        PaymentSimulator = _scope.ServiceProvider.GetRequiredService<IPaymentSimulator>();
    }

    protected async Task CleanDatabaseAsync()
    {
        await DbContext.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM payments.inbox_message_consumers;
            DELETE FROM payments.inbox_messages;
            DELETE FROM payments.outbox_message_consumers;
            DELETE FROM payments.outbox_messages;
            DELETE FROM payments.organization_members;
            DELETE FROM payments.organizations;
            DELETE FROM payments.sellers;
            DELETE FROM payments.audit_log;
            DELETE FROM payments.payment_connections;
            DELETE FROM payments.payment_refunds;
            DELETE FROM payments.payments;
            DELETE FROM payments.customers;
            DELETE FROM payments.events;
            """);
    }

    public void Dispose()
    {
        _scope.Dispose();
        GC.SuppressFinalize(this);
    }
}
