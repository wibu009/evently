using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventRevisionConfiguration : IEntityTypeConfiguration<EventRevision>
{
    public void Configure(EntityTypeBuilder<EventRevision> builder)
    {
        // Append-only: the migration installs a trigger that rejects UPDATE and DELETE on this table.
        builder.ToTable("event_revisions");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Action).HasMaxLength(40);
        builder.Property(r => r.ClientIp).HasMaxLength(64);
        builder.Property(r => r.SnapshotJson).HasColumnType("jsonb");

        builder.HasOne<Event>().WithMany().HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.EventId, r.RevisionNumber }).IsUnique();
    }
}

internal sealed class EventPublishAttestationConfiguration : IEntityTypeConfiguration<EventPublishAttestation>
{
    public void Configure(EntityTypeBuilder<EventPublishAttestation> builder)
    {
        // Append-only: the migration installs a trigger that rejects UPDATE and DELETE on this table.
        builder.ToTable("event_publish_attestations");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.AttestationVersion).HasMaxLength(20);
        builder.Property(a => a.AttestationTextSha256).HasMaxLength(64);
        builder.Property(a => a.PermitReference).HasMaxLength(120);
        builder.Property(a => a.ClientIp).HasMaxLength(64);
        builder.Property(a => a.UserAgent).HasMaxLength(400);

        builder.HasOne<Event>().WithMany().HasForeignKey(a => a.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(a => a.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.EventId, a.AttestedAtUtc });
    }
}
