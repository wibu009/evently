using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Common.Infrastructure.Auditing;

public sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Action).HasMaxLength(100);

        builder.Property(a => a.Detail).HasMaxLength(500);

        builder.HasIndex(a => new { a.OrganizationId, a.OccurredAtUtc });
    }
}
