using Evently.Modules.Payments.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Payments.Infrastructure.Organizations;

internal sealed class OrganizationStatusReplicaConfiguration : IEntityTypeConfiguration<OrganizationStatusReplica>
{
    public void Configure(EntityTypeBuilder<OrganizationStatusReplica> builder)
    {
        builder.ToTable("organizations");

        builder.HasKey(o => o.OrganizationId);
    }
}
