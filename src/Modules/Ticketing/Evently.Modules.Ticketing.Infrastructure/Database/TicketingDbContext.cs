using System.Data.Common;
using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Infrastructure.Inbox;
using Evently.Common.Infrastructure.Outbox;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Organizations;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.Domain.WaitingList;
using Evently.Modules.Ticketing.Infrastructure.Customers;
using Evently.Modules.Ticketing.Infrastructure.Events;
using Evently.Modules.Ticketing.Infrastructure.Orders;
using Evently.Modules.Ticketing.Infrastructure.Orders.Fulfillment;
using Evently.Modules.Ticketing.Infrastructure.Organizations;
using Evently.Modules.Ticketing.Infrastructure.Payments;
using Evently.Modules.Ticketing.Infrastructure.PromoCodes;
using Evently.Modules.Ticketing.Infrastructure.Refunds;
using Evently.Modules.Ticketing.Infrastructure.Revenue;
using Evently.Modules.Ticketing.Infrastructure.Tickets;
using Evently.Modules.Ticketing.Infrastructure.WaitingList;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Evently.Modules.Ticketing.Infrastructure.Database;

public sealed class TicketingDbContext(DbContextOptions<TicketingDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Customer> Customers { get; set; }
    internal DbSet<Event> Events { get; set; }
    internal DbSet<TicketType> TicketTypes { get; set; }
    internal DbSet<Order> Orders { get; set; }
    internal DbSet<OrderItem> OrderItems { get; set; }
    internal DbSet<Ticket> Tickets { get; set; }
    internal DbSet<OrderPaymentReplica> Payments { get; set; }
    internal DbSet<PaymentConnectionReplica> PaymentConnections { get; set; }
    internal DbSet<PromoCode> PromoCodes { get; set; }
    internal DbSet<WaitingListEntry> WaitingListEntries { get; set; }
    internal DbSet<OrganizationMembership> OrganizationMemberships { get; set; }
    internal DbSet<OrganizationStatusReplica> OrganizationStatuses { get; set; }
    internal DbSet<SellerReplica> Sellers { get; set; }
    internal DbSet<RevenueEntry> RevenueLedger { get; set; }
    internal DbSet<SellerFeeAccount> SellerFeeAccounts { get; set; }
    internal DbSet<FeeSettlement> FeeSettlements { get; set; }
    internal DbSet<TicketTransfer> TicketTransfers { get; set; }

    internal DbSet<OrderRefund> OrderRefunds { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Ticketing);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new EventConfiguration());
        modelBuilder.ApplyConfiguration(new TicketTypeConfiguration());
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
        modelBuilder.ApplyConfiguration(new OrderItemConfiguration());
        modelBuilder.ApplyConfiguration(new TicketConfiguration());
        modelBuilder.ApplyConfiguration(new OrderPaymentReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConnectionReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new PromoCodeConfiguration());
        modelBuilder.ApplyConfiguration(new WaitingListEntryConfiguration());
        modelBuilder.ApplyConfiguration(new OrderFulfillmentStateConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationStatusReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new SellerReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());
        modelBuilder.ApplyConfiguration(new RevenueEntryConfiguration());
        modelBuilder.ApplyConfiguration(new SellerFeeAccountConfiguration());
        modelBuilder.ApplyConfiguration(new FeeSettlementConfiguration());
        modelBuilder.ApplyConfiguration(new TicketTransferConfiguration());
        modelBuilder.ApplyConfiguration(new OrderRefundConfiguration());
        modelBuilder.ApplyConfiguration(new OrderRefundTicketConfiguration());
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
