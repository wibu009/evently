using Evently.Modules.Events.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Events.Infrastructure.Events;

internal sealed class EventSalesDayConfiguration : IEntityTypeConfiguration<EventSalesDay>
{
    public void Configure(EntityTypeBuilder<EventSalesDay> builder)
    {
        builder.ToTable("event_sales_days");

        builder.HasKey(s => new { s.EventId, s.Day });

        builder.HasIndex(s => s.Day);
    }
}
