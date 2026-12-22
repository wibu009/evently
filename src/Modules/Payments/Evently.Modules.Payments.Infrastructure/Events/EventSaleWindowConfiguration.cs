using Evently.Modules.Payments.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Payments.Infrastructure.Events;

internal sealed class EventSaleWindowConfiguration : IEntityTypeConfiguration<EventSaleWindow>
{
    public void Configure(EntityTypeBuilder<EventSaleWindow> builder)
    {
        builder.ToTable("events");

        builder.HasKey(e => e.EventId);
        builder.HasIndex(e => new { e.OrganizationId, e.StartAtUtc });
    }
}
