using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.Attendees.CheckInAttendee;
using Evently.Modules.Attendance.Application.Attendees.CheckInTicketByCode;
using Evently.Modules.Attendance.Application.Organizations.ApplyMembershipChange;
using Evently.Modules.Attendance.Application.Tickets.CreateTicket;
using Evently.Modules.Attendance.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Attendance.IntegrationTests.Organizations;

/// <summary>Door staff can only open the doors of their own organization's events.</summary>
public class DoorIsolationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_DenyCheckIn_WhenStaffBelongsToAnotherOrganization()
    {
        // Arrange
        Guid attendeeId = await Sender.CreateAttendeeAsync(Guid.CreateVersion7());
        Guid eventId = await Sender.CreateEventAsync(Guid.CreateVersion7());
        string code = await CreateTicketWithCodeAsync(attendeeId, eventId);

        var rivalStaff = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(rivalStaff, Guid.CreateVersion7());

        // Act
        Result<CheckInTicketByCodeResponse> result = await Sender.Send(new CheckInTicketByCodeCommand(rivalStaff, eventId, code));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_RefuseTicket_OfAnotherEventAtThisDoor()
    {
        // Arrange
        Guid attendeeId = await Sender.CreateAttendeeAsync(Guid.CreateVersion7());
        Guid doorEventId = await Sender.CreateEventAsync(Guid.CreateVersion7());
        Guid otherEventId = await Sender.CreateEventAsync(Guid.CreateVersion7());
        string code = await CreateTicketWithCodeAsync(attendeeId, otherEventId);

        // Act
        Result<CheckInTicketByCodeResponse> result = await Sender.Send(
            new CheckInTicketByCodeCommand(CommandHelpers.DoorStaffId, doorEventId, code));

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Outcome.Should().Be("WrongEvent");
    }

    [Fact]
    public async Task Should_CheckIn_WhenStaffScansOwnEventTicket()
    {
        // Arrange
        Guid attendeeId = await Sender.CreateAttendeeAsync(Guid.CreateVersion7());
        Guid eventId = await Sender.CreateEventAsync(Guid.CreateVersion7());
        string code = await CreateTicketWithCodeAsync(attendeeId, eventId);

        // Act
        Result<CheckInTicketByCodeResponse> first = await Sender.Send(new CheckInTicketByCodeCommand(CommandHelpers.DoorStaffId, eventId, code));
        Result<CheckInTicketByCodeResponse> second = await Sender.Send(new CheckInTicketByCodeCommand(CommandHelpers.DoorStaffId, eventId, code));

        // Assert
        first.Value.Outcome.Should().Be("CheckedIn");
        second.Value.Outcome.Should().Be("Duplicate");
    }

    [Fact]
    public async Task Should_DenyCheckIn_WhenRoleCannotScan()
    {
        // Arrange — finance members see sales but do not work the door
        var organizationId = Guid.CreateVersion7();
        Guid eventId = await Sender.CreateEventAsync(Guid.CreateVersion7(), organizationId);
        var finance = Guid.CreateVersion7();
        await Sender.JoinOrganizationAsync(finance, organizationId, OrganizationRole.Finance);

        // Act
        Result result = await Sender.Send(new CheckInAttendeeCommand(finance, eventId, Guid.CreateVersion7()));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    [Fact]
    public async Task Should_DenyCheckIn_AfterRemoval_EvenWhenAnOlderMessageArrivesLate()
    {
        // Arrange
        var organizationId = Guid.CreateVersion7();
        Guid eventId = await Sender.CreateEventAsync(Guid.CreateVersion7(), organizationId);
        var staff = Guid.CreateVersion7();
        DateTime joinedAt = DateTime.UtcNow.AddMinutes(-5);

        await Sender.Send(new ApplyMembershipChangeCommand(organizationId, staff, OrganizationRole.DoorStaff, IsMember: true, joinedAt));
        await Sender.Send(new ApplyMembershipChangeCommand(organizationId, staff, OrganizationRole.DoorStaff, IsMember: false, joinedAt.AddMinutes(2)));

        // the "joined" message is redelivered after the removal
        await Sender.Send(new ApplyMembershipChangeCommand(organizationId, staff, OrganizationRole.DoorStaff, IsMember: true, joinedAt));

        // Act
        Result result = await Sender.Send(new CheckInAttendeeCommand(staff, eventId, Guid.CreateVersion7()));

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }

    private async Task<string> CreateTicketWithCodeAsync(Guid attendeeId, Guid eventId)
    {
        string code = Ulid.NewUlid().ToString();
        Result result = await Sender.Send(new CreateTicketCommand(Guid.CreateVersion7(), attendeeId, eventId, code));
        result.IsSuccess.Should().BeTrue();

        return code;
    }
}
