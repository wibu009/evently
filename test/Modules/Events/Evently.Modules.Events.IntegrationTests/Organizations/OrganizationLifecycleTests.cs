using Evently.Common.Application.Auditing;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;
using Evently.Modules.Events.Application.Console.GetOrganizations;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEvent;
using Evently.Modules.Events.Application.Organizations.GetAuditLog;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Events.IntegrationTests.Organizations;

/// <summary>Console moderation, the unverified limits and the audit trail.</summary>
public class OrganizationLifecycleTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly Guid StaffId = Guid.CreateVersion7();

    private async Task<(Guid OrganizationId, Guid EventId)> DraftEventWithTierAsync(Guid? organizationId = null, decimal quantity = 100)
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid orgId = organizationId ?? await Sender.CreateOrganizationAsync();
        Guid eventId = await Sender.CreateEventAsync(categoryId, organizationId: orgId);
        Result<Guid> tier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "General", 20m, "USD", quantity));
        tier.IsSuccess.Should().BeTrue();

        return (orgId, eventId);
    }

    private Task<Result> ChangeStatusAsync(Guid organizationId, OrganizationStatusAction action, string? reason = null) =>
        Sender.Send(new ChangeOrganizationStatusCommand(StaffId, organizationId, action, reason));

    [Fact]
    public async Task SuspendedOrganization_CannotEdit_UntilReinstated()
    {
        (Guid orgId, Guid eventId) = await DraftEventWithTierAsync();

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Suspend, "Chargebacks under review")).IsSuccess.Should().BeTrue();

        Result whileSuspended = await Sender.Send(new UpdateEventCommand(CommandHelpers.ActorId, eventId, "New title", "d", "l"));
        whileSuspended.Error.Should().Be(OrganizationErrors.Suspended);

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Reinstate)).IsSuccess.Should().BeTrue();

        Result afterReinstate = await Sender.Send(new UpdateEventCommand(CommandHelpers.ActorId, eventId, "New title", "d", "l"));
        afterReinstate.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Suspension_RequiresAReason()
    {
        (Guid orgId, _) = await DraftEventWithTierAsync();

        Result result = await ChangeStatusAsync(orgId, OrganizationStatusAction.Suspend, "  ");

        result.Error.Code.Should().Be("Organizations.InvalidStatusReason");
    }

    [Fact]
    public async Task UnverifiedOrganization_IsLimitedInLiveEvents_UntilVerified()
    {
        Guid orgId = await Sender.CreateOrganizationAsync();
        for (int i = 0; i < UnverifiedOrganizationLimits.MaxLiveEvents; i++)
        {
            (_, Guid live) = await DraftEventWithTierAsync(orgId);
            (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, live))).IsSuccess.Should().BeTrue();
        }

        (_, Guid oneTooMany) = await DraftEventWithTierAsync(orgId);

        Result refused = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, oneTooMany));
        refused.Error.Should().Be(OrganizationErrors.UnverifiedLiveEventLimit);

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Verify)).IsSuccess.Should().BeTrue();

        Result accepted = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, oneTooMany));
        accepted.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task UnverifiedOrganization_IsLimitedInCapacityPerEvent()
    {
        (_, Guid eventId) = await DraftEventWithTierAsync(quantity: UnverifiedOrganizationLimits.MaxCapacityPerEvent);

        Result<Guid> extraTier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "VIP", 90m, "USD", 1));

        extraTier.Error.Should().Be(OrganizationErrors.UnverifiedCapacityLimit);
    }

    [Fact]
    public async Task OrganizerCommands_AreAudited_IncludingDeniedAttempts()
    {
        (Guid orgId, Guid eventId) = await DraftEventWithTierAsync();
        var outsider = Guid.CreateVersion7();

        await Sender.Send(new UpdateEventCommand(CommandHelpers.ActorId, eventId, "Renamed", "d", "l"));
        await Sender.Send(new UpdateEventCommand(outsider, eventId, "Hijack", "d", "l"));

        Result<IReadOnlyList<AuditEntryResponse>> log = await Sender.Send(new GetOrganizationAuditLogQuery(CommandHelpers.ActorId, orgId));

        log.IsSuccess.Should().BeTrue();
        log.Value.Should().Contain(e => e.Action == "UpdateEvent" && e.Outcome == "Succeeded" && e.ActorId == CommandHelpers.ActorId);
        log.Value.Should().Contain(e => e.Action == "UpdateEvent" && e.Outcome == "Denied" && e.ActorId == outsider);
        log.Value.Should().Contain(e => e.Action == "CreateTicketType" && e.TargetId == eventId);
    }

    [Fact]
    public async Task Console_ListsOrganizations_ByStatus()
    {
        (Guid orgId, _) = await DraftEventWithTierAsync();
        await ChangeStatusAsync(orgId, OrganizationStatusAction.Suspend, "Fraud report");

        Result<IReadOnlyList<PlatformOrganizationResponse>> suspended = await Sender.Send(new GetPlatformOrganizationsQuery("Suspended", null));

        suspended.Value.Should().Contain(o => o.Id == orgId && o.StatusReason == "Fraud report" && o.Events == 1);
    }
}
