using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Infrastructure.Inbox;
using Evently.Common.Infrastructure.Outbox;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Domain.Events;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.Infrastructure.BlockedIdentities;
using Evently.Modules.Organizations.Infrastructure.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Evently.Modules.Organizations.Infrastructure.Database;

public sealed class OrganizationsDbContext(DbContextOptions<OrganizationsDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Organization> Organizations { get; set; }
    internal DbSet<OrganizationMember> OrganizationMembers { get; set; }
    internal DbSet<SellerAgreementAcceptance> SellerAgreementAcceptances { get; set; }
    internal DbSet<BlockedIdentity> BlockedIdentities { get; set; }
    internal DbSet<OrganizationEventReplica> OrganizationEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Organizations);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogEntryConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationMemberConfiguration());
        modelBuilder.ApplyConfiguration(new SellerAgreementAcceptanceConfiguration());
        modelBuilder.ApplyConfiguration(new BlockedIdentityConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationEventReplicaConfiguration());
    }
}
