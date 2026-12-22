using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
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
        builder.HasIndex(r => r.ReferenceNumber).IsUnique();
        builder.HasIndex(r => new { r.Status, r.ReportedAtUtc });
        builder.HasIndex(r => r.EventId);
    }
}
