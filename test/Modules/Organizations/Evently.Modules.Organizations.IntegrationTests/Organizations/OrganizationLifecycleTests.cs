using Evently.Common.Application.Auditing;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Events;
using Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;
using Evently.Modules.Organizations.Application.Organizations.GetAuditLog;
using Evently.Modules.Organizations.Application.Organizations.GetPlatformOrganizations;
using Evently.Modules.Organizations.Application.Organizations.InviteMember;
using Evently.Modules.Organizations.Application.Organizations.RequestVerification;
using Evently.Modules.Organizations.Application.Organizations.UpdateOrganization;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.IntegrationTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Organizations.IntegrationTests.Organizations;

public class OrganizationLifecycleTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly Guid StaffId = Guid.CreateVersion7();

    private Task<Result> ChangeStatusAsync(Guid organizationId, OrganizationStatusAction action, string? reason = null) =>
        Sender.Send(new ChangeOrganizationStatusCommand(StaffId, organizationId, action, reason));

    [Fact]
    public async Task Suspension_RequiresAReason()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();

        Result result = await ChangeStatusAsync(orgId, OrganizationStatusAction.Suspend, "  ");

        result.Error.Code.Should().Be("Organizations.InvalidStatusReason");
    }

    [Fact]
    public async Task VerificationRequest_ReachesStaff_AndIsAnsweredByVerifying()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();

        Result requested = await Sender.Send(new RequestVerificationCommand(CommandHelpers.ActorId, orgId, "We run a 2,000-seat venue."));
        Result again = await Sender.Send(new RequestVerificationCommand(CommandHelpers.ActorId, orgId, null));
        Result<IReadOnlyList<PlatformOrganizationResponse>> queue = await Sender.Send(new GetPlatformOrganizationsQuery("Unverified", null));

        requested.IsSuccess.Should().BeTrue();
        again.Error.Should().Be(OrganizationErrors.VerificationAlreadyRequested);
        queue.Value[0].Id.Should().Be(orgId);
        queue.Value[0].VerificationRequestNote.Should().Be("We run a 2,000-seat venue.");

        (await ChangeStatusAsync(orgId, OrganizationStatusAction.Verify)).IsSuccess.Should().BeTrue();

        Result<IReadOnlyList<PlatformOrganizationResponse>> verified = await Sender.Send(new GetPlatformOrganizationsQuery("Verified", null));
        verified.Value.Should().Contain(o => o.Id == orgId && o.VerificationRequestedAtUtc == null);
    }

    [Fact]
    public async Task Console_ListsOrganizations_ByStatus_WithSyncedEventCounts()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();
        await Sender.Send(new SyncOrganizationEventCommand(Guid.CreateVersion7(), orgId, Status: 0, DateTime.UtcNow.AddDays(5), null, DateTime.UtcNow));
        await ChangeStatusAsync(orgId, OrganizationStatusAction.Suspend, "Fraud report");

        Result<IReadOnlyList<PlatformOrganizationResponse>> suspended = await Sender.Send(new GetPlatformOrganizationsQuery("Suspended", null));

        suspended.Value.Should().Contain(o => o.Id == orgId && o.StatusReason == "Fraud report" && o.Events == 1);
    }

    [Fact]
    public async Task OnlyOwners_CanInvite()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();

        Result<Guid> result = await Sender.Send(new InviteMemberCommand(Guid.CreateVersion7(), orgId, "x@evently.test", OrganizationRole.Owner));

        result.Error.Should().Be(OrganizationErrors.AccessDenied);
    }

    [Fact]
    public async Task OwnerCommands_AreAudited_IncludingDeniedAttempts()
    {
        await CleanDatabaseAsync();
        Guid orgId = await Sender.CreateOrganizationAsync();
        var outsider = Guid.CreateVersion7();

        await Sender.Send(new UpdateOrganizationCommand(CommandHelpers.ActorId, orgId, "Renamed Org", "Updated description"));
        await Sender.Send(new UpdateOrganizationCommand(outsider, orgId, "Hijack Org", "Nope"));

        Result<IReadOnlyList<AuditEntryResponse>> log = await Sender.Send(new GetOrganizationOrgAuditLogQuery(CommandHelpers.ActorId, orgId));

        log.IsSuccess.Should().BeTrue();
        log.Value.Should().Contain(e => e.Action == "UpdateOrganization" && e.Outcome == "Succeeded" && e.ActorId == CommandHelpers.ActorId);
        log.Value.Should().Contain(e => e.Action == "UpdateOrganization" && e.Outcome == "Denied" && e.ActorId == outsider);
    }
}
