using Evently.Common.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Events;

internal sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.HasKey(e => e.Id);

        builder.HasIndex(e => e.OrganizationId);

        // Events from before the policy existed keep what buyers were used to: a refund until the day before.
        builder.Property(e => e.RefundPolicy).HasDefaultValue(RefundPolicy.OneDay).HasSentinel((RefundPolicy)(-1));
    }
}
