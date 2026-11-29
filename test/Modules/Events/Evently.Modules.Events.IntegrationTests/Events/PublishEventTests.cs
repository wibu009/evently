using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using Evently.Modules.Events.Domain.Organizations;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Events;

public class PublishEventTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Should_ReturnFailure_WhenEventDoesNotExist()
    {
        // Arrange
        var eventId = Guid.CreateVersion7();

        var command = new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation);

        // Act
        Result result = await Sender.Send(command);

        // Assert
        result.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task Should_ReturnFailure_WhenEventDoesNotHaveAnyTicketTypes()
    {
        // Arrange
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId);

        var command = new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation);

        // Act
        Result result = await Sender.Send(command);

        //Assert
        result.Error.Should().Be(EventErrors.NoTicketsFound);
    }

    [Fact]
    public async Task Should_ReturnSuccess_WhenEventIsPublished()
    {
        // Arrange
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId);
        await Sender.CreateTicketTypeAsync(eventId);

        var command = new PublishEventCommand(CommandHelpers.ActorId, eventId, CommandHelpers.Attestation);

        // Act
        Result result = await Sender.Send(command);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Should_RefusePublishing_WithoutThePublishingDeclaration()
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId);
        await Sender.CreateTicketTypeAsync(eventId);

        Result result = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, eventId));

        result.Error.Should().Be(EventErrors.AttestationRequired);
    }
}
