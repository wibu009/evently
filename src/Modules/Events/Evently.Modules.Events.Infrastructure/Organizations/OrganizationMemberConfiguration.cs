using Evently.Modules.Events.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Organizations;

internal sealed class OrganizationMemberConfiguration : IEntityTypeConfiguration<OrganizationMember>
{
    public void Configure(EntityTypeBuilder<OrganizationMember> builder)
    {
        builder.ToTable("organization_members");
        builder.HasKey(m => m.Id);
        // Ids are generated in the domain: a new member added to a loaded organization must INSERT.
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Email).HasMaxLength(320).IsRequired();
        builder.Ignore(m => m.IsActive);

        // One seat per email and per user inside an organization; fast "my organizations" lookups.
        builder.HasIndex(m => new { m.OrganizationId, m.Email }).IsUnique();
        builder.HasIndex(m => new { m.OrganizationId, m.UserId }).IsUnique().HasFilter("user_id IS NOT NULL");
        builder.HasIndex(m => m.UserId);
        builder.HasIndex(m => m.Email);
    }
}
