using Evently.Modules.Payments.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Payments.Infrastructure.Customers;

internal sealed class CustomerReplicaConfiguration : IEntityTypeConfiguration<CustomerReplica>
{
    public void Configure(EntityTypeBuilder<CustomerReplica> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Email).HasMaxLength(300);
        builder.Property(c => c.FirstName).HasMaxLength(200);
        builder.Property(c => c.LastName).HasMaxLength(200);

        builder.HasIndex(c => c.Email);
    }
}
