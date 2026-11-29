using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Moderation;

internal sealed class ModerationReportConfiguration : IEntityTypeConfiguration<ModerationReport>
{
    public void Configure(EntityTypeBuilder<ModerationReport> builder)
    {
        builder.ToTable("moderation_reports");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Details).HasMaxLength(ModerationReport.MaxDetailsLength);
        builder.Property(r => r.ReporterEmail).HasMaxLength(ModerationReport.MaxEmailLength);
        builder.Property(r => r.EvidenceUrl).HasMaxLength(ModerationReport.MaxUrlLength);
        builder.Property(r => r.ReferenceNumber).HasMaxLength(24);
        builder.Property(r => r.ResolutionNote).HasMaxLength(500);

        builder.HasOne<Event>().WithMany().HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organization>().WithMany().HasForeignKey(r => r.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => r.ReferenceNumber).IsUnique();
        builder.HasIndex(r => new { r.Status, r.ReportedAtUtc });
        builder.HasIndex(r => r.EventId);
    }
}

internal sealed class BlockedIdentityConfiguration : IEntityTypeConfiguration<BlockedIdentity>
{
    public void Configure(EntityTypeBuilder<BlockedIdentity> builder)
    {
        builder.ToTable("blocked_identities");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.ValueHash).HasMaxLength(64);
        builder.Property(b => b.MaskedHint).HasMaxLength(64);
        builder.Property(b => b.Reason).HasMaxLength(300);

        builder.HasIndex(b => new { b.Kind, b.ValueHash, b.IsActive });
    }
}
