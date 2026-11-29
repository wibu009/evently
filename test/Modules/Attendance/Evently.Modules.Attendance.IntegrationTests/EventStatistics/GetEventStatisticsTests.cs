using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Attendance.Application.EventStatistics.GetEventStatistics;
using Evently.Modules.Attendance.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Attendance.IntegrationTests.EventStatistics;

public class GetEventStatisticsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnNotFound_WhenEventDoesNotExist()
    {
        // Arrange
        var query = new GetEventStatisticsQuery(CommandHelpers.DoorStaffId, Guid.CreateVersion7());

        // Act
        Result<Application.EventStatistics.EventStatistics> result = await Sender.Send(query);

        // Assert
        result.Error.Should().Be(OrganizationAccess.Denied);
    }
}
