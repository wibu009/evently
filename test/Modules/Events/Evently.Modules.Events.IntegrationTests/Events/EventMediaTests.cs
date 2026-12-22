using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Modules.Events.Application.Events.AddEventImage;
using Evently.Modules.Events.Application.Events.GetEvent;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Events;

public class EventMediaTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task AddMedia_StoresPhotosClipsAndVideos_InOrder()
    {
        // Regression: the image id is set by the domain, and EF used to treat every new gallery item as an existing
        // row (UPDATE → 0 rows → DbUpdateConcurrencyException), so adding media from Studio always failed.
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId);

        Result<Guid> photo = await Sender.Send(new AddEventImageCommand(
            CommandHelpers.ActorId, eventId, "https://images.example.com/cover.jpg", SetAsCover: true));
        Result<Guid> clip = await Sender.Send(new AddEventImageCommand(
            CommandHelpers.ActorId, eventId, "https://media.example.com/loop.mp4", SetAsCover: false));
        Result<Guid> video = await Sender.Send(new AddEventImageCommand(
            CommandHelpers.ActorId, eventId, "https://youtu.be/dQw4w9WgXcQ", SetAsCover: false));

        photo.IsSuccess.Should().BeTrue();
        clip.IsSuccess.Should().BeTrue();
        video.IsSuccess.Should().BeTrue();

        EventResponse response = (await Sender.Send(new GetEventQuery(eventId))).Value;
        response.Images.Select(i => i.Kind).Should().Equal(
            nameof(EventMediaKind.Image), nameof(EventMediaKind.Video), nameof(EventMediaKind.YouTube));
        response.Images.Single(i => i.IsCover).ImageId.Should().Be(photo.Value);
    }
}
