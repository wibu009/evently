using Evently.Common.Application.Exceptions;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Attendees.CheckInAttendee;
using Evently.Modules.Attendance.Application.Attendees.CheckInTicketByCode;
using Evently.Modules.Attendance.Application.Tickets.VoidTicket;
using Evently.Modules.Attendance.Domain.Tickets;
using Evently.Modules.Attendance.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Attendance.IntegrationTests.Tickets;

/// <summary>A refunded ticket must not open a door, however it is presented.</summary>
public class VoidTicketTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly IntegrationTestWebAppFactory _factory = factory;

    private async Task<(Guid EventId, Ticket Ticket)> TicketAsync()
    {
        Guid attendeeId = await Sender.CreateAttendeeAsync(Guid.CreateVersion7());
        Guid eventId = await Sender.CreateEventAsync(Guid.CreateVersion7());
        Guid ticketId = await Sender.CreateTicketAsync(Guid.CreateVersion7(), attendeeId, eventId);

        return (eventId, await StoredAsync(ticketId));
    }

    private Task<Ticket> StoredAsync(Guid ticketId) => DbContext.Set<Ticket>().AsNoTracking().SingleAsync(t => t.Id == ticketId);

    [Fact]
    public async Task ARefundedTicket_IsRefused_ByCodeAndByHand()
    {
        (Guid eventId, Ticket ticket) = await TicketAsync();
        (await Sender.Send(new VoidTicketCommand(ticket.Id))).IsSuccess.Should().BeTrue();
        DateTime? voidedAt = (await StoredAsync(ticket.Id)).VoidedAtUtc;
        (await Sender.Send(new VoidTicketCommand(ticket.Id))).IsSuccess.Should().BeTrue();

        Result<CheckInTicketByCodeResponse> scanned = await Sender.Send(new CheckInTicketByCodeCommand(CommandHelpers.DoorStaffId, eventId, ticket.Code));
        Result byHand = await Sender.Send(new CheckInAttendeeCommand(CommandHelpers.DoorStaffId, eventId, ticket.Id));

        scanned.Value.Outcome.Should().Be("Voided");
        byHand.Error.Should().Be(TicketErrors.Voided);
        Ticket stored = await StoredAsync(ticket.Id);
        stored.UsedAtUtc.Should().BeNull();
        stored.VoidedAtUtc.Should().Be(voidedAt).And.NotBeNull();
    }

    [Fact]
    public async Task ATicketThatHasNotArrivedYet_MakesTheMessageComeAgain()
    {
        (await Sender.Send(new VoidTicketCommand(Guid.CreateVersion7()))).Error.Should().Be(TicketErrors.NotFound);
    }

    [Fact]
    public async Task TwoScannersAtOnce_LetOnePersonIn()
    {
        (Guid eventId, Ticket ticket) = await TicketAsync();

        bool[] admitted = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            using IServiceScope scope = _factory.Services.CreateScope();
            try
            {
                return (await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new CheckInTicketByCodeCommand(CommandHelpers.DoorStaffId, eventId, ticket.Code))).Value.Outcome == "CheckedIn";
            }
            catch (EventlyException exception) when (exception.InnerException is DbUpdateConcurrencyException)
            {
                return false; // answered with 409; scanning again says "Duplicate"
            }
        }));

        admitted.Count(a => a).Should().Be(1);
    }
}
