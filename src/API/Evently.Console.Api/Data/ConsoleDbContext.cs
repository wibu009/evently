using Microsoft.EntityFrameworkCore;

namespace Evently.Console.Api.Data;

/// <summary>
/// The staff host's own schema: who the staff accounts are, whether they are locked, what they looked at and which exports
/// were approved. No module reads it. Rows are written with Dapper; the context exists for the migrations.
/// </summary>
internal sealed class ConsoleDbContext(DbContextOptions<ConsoleDbContext> options) : DbContext(options)
{
    public const string Schema = "console";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<StaffAccount>(staff =>
        {
            staff.ToTable("staff_accounts");
            staff.HasKey(s => s.Id);
            staff.Property(s => s.Id).ValueGeneratedNever();
            staff.Property(s => s.Email).HasMaxLength(320);
            staff.Property(s => s.DisplayName).HasMaxLength(200);
            staff.Property(s => s.LockReason).HasMaxLength(500);
        });

        modelBuilder.Entity<SecurityLogEntry>(log =>
        {
            log.ToTable("security_log");
            log.HasKey(l => l.Id);
            log.Property(l => l.Id).ValueGeneratedNever();
            log.Property(l => l.Action).HasMaxLength(60);
            log.Property(l => l.Outcome).HasMaxLength(30);
            log.Property(l => l.Scope).HasMaxLength(60);
            log.Property(l => l.Resource).HasMaxLength(200);
            log.Property(l => l.Reason).HasMaxLength(500);
            log.Property(l => l.ClientAddress).HasMaxLength(64);
            log.HasIndex(l => new { l.StaffId, l.OccurredAtUtc });
            log.HasIndex(l => l.OccurredAtUtc);
        });

        modelBuilder.Entity<ExportApproval>(approval =>
        {
            approval.ToTable("export_approvals", table => table.HasCheckConstraint(
                "ck_export_approvals_second_person",
                "decided_by IS NULL OR decided_by <> requester_id"));
            approval.HasKey(a => a.Id);
            approval.Property(a => a.Id).ValueGeneratedNever();
            approval.Property(a => a.Scope).HasMaxLength(60);
            approval.Property(a => a.Resource).HasMaxLength(200);
            approval.Property(a => a.Reason).HasMaxLength(500);
            approval.HasIndex(a => new { a.Status, a.ExpiresAtUtc });
            approval.HasIndex(a => new { a.RequesterId, a.Scope, a.Resource });
        });
    }
}
