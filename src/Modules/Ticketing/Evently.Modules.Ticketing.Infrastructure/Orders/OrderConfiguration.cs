using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);

        builder.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId);

        builder.Property(o => o.Currency).HasMaxLength(3);

        builder.Property(o => o.CancellationReason).HasMaxLength(500);

        builder.Property(o => o.SellerSnapshot).HasColumnType("jsonb");

        builder.HasIndex(o => new { o.Status, o.PaymentDueUtc });

        builder.HasIndex(o => new { o.OrganizationId, o.CreatedAtUtc });
    }
}
