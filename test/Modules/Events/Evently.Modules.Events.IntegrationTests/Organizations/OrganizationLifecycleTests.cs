using Evently.Common.Application.Auditing;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;
using Evently.Modules.Events.Application.Console.GetOrganizations;
using Evently.Modules.Events.Application.Events.PublishEvent;
using Evently.Modules.Events.Application.Events.UpdateEvent;
using Evently.Modules.Events.Application.Organizations.GetAuditLog;
using Evently.Modules.Events.Application.Organizations.GetSalesAllowance;
using Evently.Modules.Events.Application.Organizations.RequestVerification;
using Evently.Modules.Events.Application.TicketTypes.CreateTicketType;
using Evently.Modules.Events.Application.TicketTypes.UpdateTicketTypePrice;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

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
            (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, live, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();
        }

        (_, Guid oneTooMany) = await DraftEventWithTierAsync(orgId);

        Result refused = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, oneTooMany, CommandHelpers.Attestation));
        refused.Error.Should().Be(OrganizationErrors.LiveEventLimit(UnverifiedOrganizationLimits.MaxLiveEvents));

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Verify)).IsSuccess.Should().BeTrue();

        Result accepted = await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, oneTooMany, CommandHelpers.Attestation));
        accepted.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task StarterOrganization_IsLimitedInPaidValuePerEvent()
    {
        // 100 × 20 USD fills the starter plan exactly.
        (_, Guid eventId) = await DraftEventWithTierAsync(quantity: 100);
        decimal max = UnverifiedOrganizationLimits.MaxPaidValuePerEvent(SalesLevel.Starter, "USD");

        Result<Guid> extraTier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "VIP", 90m, "USD", 1));

        extraTier.Error.Should().Be(OrganizationErrors.PaidValueLimit(max, 0, "USD"));
    }

    [Fact]
    public async Task FreeTickets_NeverCountAgainstTheLimit()
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid orgId = await Sender.CreateOrganizationAsync();
        Guid eventId = await Sender.CreateEventAsync(categoryId, organizationId: orgId);

        Result<Guid> freeTier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "Free entry", 0m, "USD", 20_000));

        freeTier.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task RaisingAPrice_CountsAgainstTheLimit()
    {
        Guid categoryId = await Sender.CreateCategoryAsync(Faker.Music.Genre());
        Guid orgId = await Sender.CreateOrganizationAsync();
        Guid eventId = await Sender.CreateEventAsync(categoryId, organizationId: orgId);
        Guid tier = (await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, eventId, "General", 20m, "USD", 50))).Value;

        Result withinPlan = await Sender.Send(new UpdateTicketTypePriceCommand(CommandHelpers.ActorId, tier, 40m));
        Result abovePlan = await Sender.Send(new UpdateTicketTypePriceCommand(CommandHelpers.ActorId, tier, 41m));

        withinPlan.IsSuccess.Should().BeTrue();
        abovePlan.Error.Code.Should().Be("Organizations.PaidValueLimit");
    }

    [Fact]
    public async Task CompletingAPaidEvent_GrowsTheLimits_WithoutStaff()
    {
        (Guid orgId, Guid pastEvent) = await DraftEventWithTierAsync();
        (await Sender.Send(new PublishEventCommand(CommandHelpers.ActorId, pastEvent, CommandHelpers.Attestation))).IsSuccess.Should().BeTrue();
        await DbContext.Database.ExecuteSqlAsync(
            $"UPDATE events.events SET start_at_utc = now() - interval '2 days', end_at_utc = now() - interval '1 day' WHERE id = {pastEvent}");

        (_, Guid nextEvent) = await DraftEventWithTierAsync(orgId);
        Result<Guid> biggerTier = await Sender.Send(new CreateTicketTypeCommand(CommandHelpers.ActorId, nextEvent, "VIP", 100m, "USD", 50));

        Result<SalesAllowanceResponse> allowance = await Sender.Send(new GetSalesAllowanceQuery(CommandHelpers.ActorId, orgId, nextEvent, null));

        biggerTier.IsSuccess.Should().BeTrue();
        allowance.Value.Level.Should().Be(nameof(SalesLevel.Established));
        allowance.Value.MaxPaidValuePerEvent.Should().Be(UnverifiedOrganizationLimits.MaxPaidValuePerEvent(SalesLevel.Established, "USD"));
        allowance.Value.EventPaidValue.Should().Be(7_000m);
    }

    [Fact]
    public async Task SalesAllowance_ShowsWhatIsLeft_ForAnEvent()
    {
        (Guid orgId, Guid eventId) = await DraftEventWithTierAsync(quantity: 25);

        Result<SalesAllowanceResponse> allowance = await Sender.Send(new GetSalesAllowanceQuery(CommandHelpers.ActorId, orgId, eventId, null));

        allowance.Value.Should().BeEquivalentTo(new
        {
            Level = "Starter",
            Unlimited = false,
            Currency = "USD",
            MaxPaidValuePerEvent = 2_000m,
            EventPaidValue = 500m,
            RemainingPaidValue = 1_500m,
            NextLevel = "Established",
            CompletedPaidEventsToNextLevel = 1
        });
    }

    [Fact]
    public async Task VerificationRequest_ReachesStaff_AndIsAnsweredByVerifying()
    {
        (Guid orgId, _) = await DraftEventWithTierAsync();

        Result requested = await Sender.Send(new RequestVerificationCommand(CommandHelpers.ActorId, orgId, "We run a 2,000-seat venue."));
        Result again = await Sender.Send(new RequestVerificationCommand(CommandHelpers.ActorId, orgId, null));
        Result<IReadOnlyList<PlatformOrganizationResponse>> queue = await Sender.Send(new GetPlatformOrganizationsQuery("Unverified", null));

        requested.IsSuccess.Should().BeTrue();
        again.Error.Should().Be(OrganizationErrors.VerificationAlreadyRequested);
        queue.Value[0].Id.Should().Be(orgId);
        queue.Value[0].VerificationRequestNote.Should().Be("We run a 2,000-seat venue.");

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Verify)).IsSuccess.Should().BeTrue();
        Result<SalesAllowanceResponse> allowance = await Sender.Send(new GetSalesAllowanceQuery(CommandHelpers.ActorId, orgId, null, "USD"));

        allowance.Value.Unlimited.Should().BeTrue();
        allowance.Value.VerificationRequestedAtUtc.Should().BeNull();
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
