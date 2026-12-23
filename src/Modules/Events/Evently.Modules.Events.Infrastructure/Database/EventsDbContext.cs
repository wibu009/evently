using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Infrastructure.Inbox;
using Evently.Common.Infrastructure.Outbox;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Domain.Payments;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.Infrastructure.Categories;
using Evently.Modules.Events.Infrastructure.Events;
using Evently.Modules.Events.Infrastructure.Moderation;
using Evently.Modules.Events.Infrastructure.Organizations;
using Evently.Modules.Events.Infrastructure.Payments;
using Evently.Modules.Events.Infrastructure.TicketTypes;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Events.Infrastructure.Database;

public sealed class EventsDbContext(DbContextOptions<EventsDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Event> Events { get; set; }
    internal DbSet<EventImage> EventImages { get; set; }
    internal DbSet<EventRevision> EventRevisions { get; set; }
    internal DbSet<EventPublishAttestation> EventPublishAttestations { get; set; }
    internal DbSet<Category> Categories { get; set; }
    internal DbSet<TicketType> TicketTypes { get; set; }
    internal DbSet<OrganizationReplica> Organizations { get; set; }
    internal DbSet<OrganizationMembershipReplica> OrganizationMembers { get; set; }
    internal DbSet<SellerAgreementReplica> SellerAgreementAcceptances { get; set; }
    internal DbSet<PaymentConnectionReplica> PaymentConnections { get; set; }
    internal DbSet<ModerationReport> ModerationReports { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Events);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());
        modelBuilder.ApplyConfiguration(new EventSalesDayConfiguration());
        modelBuilder.ApplyConfiguration(new EventConfiguration());
        modelBuilder.ApplyConfiguration(new EventImageConfiguration());
        modelBuilder.ApplyConfiguration(new EventRevisionConfiguration());
        modelBuilder.ApplyConfiguration(new EventPublishAttestationConfiguration());
        modelBuilder.ApplyConfiguration(new TicketTypeConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationMembershipReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new SellerAgreementReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConnectionReplicaConfiguration());
        modelBuilder.ApplyConfiguration(new ModerationReportConfiguration());
    }
}
