using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Infrastructure.Inbox;
using Evently.Common.Infrastructure.Outbox;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Domain.Customers;
using Evently.Modules.Payments.Domain.Events;
using Evently.Modules.Payments.Domain.Organizations;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Customers;
using Evently.Modules.Payments.Infrastructure.Events;
using Evently.Modules.Payments.Infrastructure.Organizations;
using Evently.Modules.Payments.Infrastructure.Payments;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace Evently.Modules.Payments.Infrastructure.Database;

public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options)
    : DbContext(options), IUnitOfWork
{
    internal DbSet<Payment> Payments { get; set; }

    internal DbSet<PaymentRefund> PaymentRefunds { get; set; }

    internal DbSet<PaymentConnection> PaymentConnections { get; set; }

    internal DbSet<OrganizationMembership> OrganizationMemberships { get; set; }

    internal DbSet<OrganizationStatusReplica> OrganizationStatuses { get; set; }

    internal DbSet<SellerReplica> Sellers { get; set; }

    internal DbSet<CustomerReplica> Customers { get; set; }

    internal DbSet<EventSaleWindow> Events { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Payments);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());

        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentRefundConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConnectionConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationStatusReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new SellerReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new EventSaleWindowConfiguration());
    }

    public async Task<DbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await Database.CurrentTransaction.DisposeAsync();
        }

        IDbContextTransaction transaction = await Database.BeginTransactionAsync(cancellationToken);

        return new UnitOfWorkTransaction(transaction);
    }
}
