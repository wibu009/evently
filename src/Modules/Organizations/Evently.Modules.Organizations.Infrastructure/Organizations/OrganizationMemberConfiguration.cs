using Evently.Modules.Organizations.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Organizations.Infrastructure.Organizations;

internal sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("organization_members");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Email).HasMaxLength(320).IsRequired();
        builder.Ignore(m => m.IsActive);

        builder.HasIndex(m => new { m.OrganizationId, m.Email }).IsUnique();
        builder.HasIndex(m => new { m.OrganizationId, m.UserId }).IsUnique().HasFilter("user_id IS NOT NULL");
        builder.HasIndex(m => m.OwnerExitAtUtc).HasFilter("owner_exit_at_utc IS NOT NULL");
        builder.HasIndex(m => m.UserId);
        builder.HasIndex(m => m.Email);
    }
}
