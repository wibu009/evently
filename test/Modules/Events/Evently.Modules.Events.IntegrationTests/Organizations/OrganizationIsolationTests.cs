using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEvent;
using Evently.Modules.Events.Application.Organizations.AcceptInvitations;
using Evently.Modules.Events.Application.Organizations.CreateOrganization;
using Evently.Modules.Events.Application.Organizations.InviteMember;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Organizations;

public class OrganizationIsolationTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private async Task<Guid> CreateDraftEventAsync()
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        return await Sender.CreateEventAsync(categoryId);
    }

    [Fact]
    public async Task AnotherOrganization_CannotTouchTheEvent()
    {
        await CleanDatabaseAsync();
        Guid eventId = await CreateDraftEventAsync();

        var rival = Guid.CreateVersion7();
        await Sender.Send(new CreateOrganizationCommand(rival, "rival@evently.test", "Rival Live", $"rival-{Guid.NewGuid():N}"[..20]));

        Result update = await Sender.Send(new UpdateEventCommand(rival, eventId, "Hijacked", "x", "x"));
        Result publish = await Sender.Send(new PublishEventCommand(rival, eventId, CommandHelpers.Attestation));

        update.Error.Should().Be(OrganizationErrors.AccessDenied);
        publish.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task DoorStaff_CanJoin_ButCannotEditEvents()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await Sender.CreateOrganizationAsync();
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid eventId = await Sender.CreateEventAsync(categoryId, organizationId: organizationId);

        var doorStaff = Guid.CreateVersion7();
        const string email = "door@evently.test";
        Result<Guid> invited = await Sender.Send(new InviteMemberCommand(CommandHelpers.ActorId, organizationId, email, OrganizationRole.DoorStaff));
        invited.IsSuccess.Should().BeTrue();

        Result<int> accepted = await Sender.Send(new AcceptInvitationsCommand(doorStaff, email));
        accepted.Value.Should().Be(1);

        Result update = await Sender.Send(new UpdateEventCommand(doorStaff, eventId, "Nope", "x", "x"));
        update.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task OnlyOwners_CanInvite()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await Sender.CreateOrganizationAsync();

        Result<Guid> result = await Sender.Send(new InviteMemberCommand(Guid.CreateVersion7(), organizationId, "x@evently.test", OrganizationRole.Owner));

        result.Error.Should().Be(OrganizationErrors.AccessDenied);
    }
}
