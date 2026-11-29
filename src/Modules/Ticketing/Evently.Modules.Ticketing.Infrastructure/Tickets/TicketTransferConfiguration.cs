using Evently.Modules.Ticketing.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Ticketing.Infrastructure.Tickets;

internal sealed class TicketTransferConfiguration : IEntityTypeConfiguration<TicketTransfer>
{
    public void Configure(EntityTypeBuilder<TicketTransfer> builder)
    {
        builder.ToTable("ticket_transfers");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.RecipientEmail).HasMaxLength(254);

        builder.Property(t => t.Message).HasMaxLength(TicketTransfer.MaxMessageLength);

        // At most one open offer per ticket, even under concurrent requests.
        builder.HasIndex(t => t.TicketId).IsUnique().HasFilter("status = 0");

        builder.HasIndex(t => new { t.RecipientEmail, t.Status });

        builder.HasIndex(t => new { t.FromCustomerId, t.CreatedAtUtc });

        builder.HasIndex(t => new { t.Status, t.ExpiresAtUtc });
    }
}
