using Evently.Modules.Attendance.Application.Organizations.ApplyMembershipChange;
using Evently.Common.Domain.Organizations;
using Bogus;
using Evently.Common.Domain;
using Evently.Modules.Attendance.Application.Attendees.CreateAttendee;
using Evently.Modules.Attendance.Application.Events.CreateEvent;
using Evently.Modules.Attendance.Application.Tickets.CreateTicket;
using FluentAssertions;
using MediatR;

namespace Evently.Modules.Attendance.IntegrationTests.Abstractions;

internal static class CommandHelpers
{
    /// <summary>The organizer every test event belongs to.</summary>
    internal static readonly Guid OrganizationId = Guid.CreateVersion7();

    /// <summary>Door staff of <see cref="OrganizationId"/>; check-ins act as this user.</summary>
    internal static readonly Guid DoorStaffId = Guid.CreateVersion7();

    /// <summary>Replicates a membership the way the Events module's integration event does.</summary>
    internal static async Task JoinOrganizationAsync(
        this ISender sender,
        Guid userId,
        Guid organizationId,
        OrganizationRole role = OrganizationRole.DoorStaff)
    {
        Result result = await sender.Send(new ApplyMembershipChangeCommand(organizationId, userId, role, IsMember: true, DateTime.UtcNow));

        result.IsSuccess.Should().BeTrue();
    }

    internal static async Task<Guid> CreateAttendeeAsync(this ISender sender, Guid attendeeId)
    {
        var faker = new Faker();
        Result result = await sender.Send(
            new CreateAttendeeCommand(
                attendeeId, 
                faker.Internet.Email(),
                faker.Name.FirstName(),
                faker.Name.LastName()));

        result.IsSuccess.Should().BeTrue();

        return attendeeId;
    }

    internal static async Task<Guid> CreateTicketAsync(
        this ISender sender,
        Guid ticketId,
        Guid attendeeId,
        Guid eventId)
    {
        Result result = await sender.Send(
            new CreateTicketCommand(
                ticketId,
                attendeeId,
                eventId,
                Ulid.NewUlid().ToString()));

        result.IsSuccess.Should().BeTrue();

        return ticketId;
    }

    internal static async Task<Guid> CreateEventAsync(this ISender sender, Guid eventId, Guid? organizationId = null)
    {
        Guid ownerId = organizationId ?? OrganizationId;
        await sender.JoinOrganizationAsync(DoorStaffId, ownerId);
        var faker = new Faker();
        Result result = await sender.Send(
            new CreateEventCommand(
                eventId,
                ownerId,
                faker.Music.Genre(),
                faker.Music.Genre(),
                faker.Address.StreetAddress(),
                DateTime.UtcNow.AddMinutes(10),
                null));

        result.IsSuccess.Should().BeTrue();

        return eventId; 
    }
}
