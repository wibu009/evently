using Evently.Modules.Attendance.Domain.Attendees;
using Evently.Modules.Attendance.Domain.Events;
using Evently.Modules.Attendance.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Evently.Modules.Attendance.Infrastructure.Tickets;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.Code).HasMaxLength(30);

        builder.HasIndex(t => t.Code).IsUnique();
        
        // Two scanners reading the same ticket at the same moment: only one of them lets the person in.
        builder.Property(t => t.UsedAtUtc).IsConcurrencyToken();

        builder.HasOne<Attendee>().WithMany().HasForeignKey(t => t.AttendeeId);
        builder.HasOne<Event>().WithMany().HasForeignKey(t => t.EventId);
    }
}
