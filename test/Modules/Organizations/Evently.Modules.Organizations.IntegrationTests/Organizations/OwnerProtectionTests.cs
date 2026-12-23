using Evently.Common.Application.Email;
using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Application.Organizations;
using Evently.Modules.Organizations.Application.Organizations.AcceptInvitations;
using Evently.Modules.Organizations.Application.Organizations.Alerts;
using Evently.Modules.Organizations.Application.Organizations.CancelOwnerExit;
using Evently.Modules.Organizations.Application.Organizations.CreateOrganization;
using Evently.Modules.Organizations.Application.Organizations.GetOrganization;
using Evently.Modules.Organizations.Application.Organizations.InviteMember;
using Evently.Modules.Organizations.Application.Organizations.RemoveMember;
using Evently.Modules.Organizations.Application.Organizations.Seller;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.Infrastructure.Organizations;
using Evently.Modules.Organizations.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Quartz;

namespace Evently.Modules.Organizations.IntegrationTests.Organizations;

/// <summary>What the other owners can still do, and hear about, when one owner account is stolen.</summary>
public class OwnerProtectionTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private readonly Guid _founder = Guid.CreateVersion7();
    private readonly Guid _second = Guid.CreateVersion7();
    private readonly string _name = $"Protected {Guid.NewGuid():N}";
    private readonly string _founderEmail = $"founder-{Guid.NewGuid():N}@evently.test";
    private readonly string _secondEmail = $"second-{Guid.NewGuid():N}@evently.test";

    private async Task<Guid> CreateWithTwoOwnersAsync()
    {
        Result<Guid> created = await Sender.Send(new CreateOrganizationCommand(_founder, _founderEmail, _name, $"org-{Guid.NewGuid():N}"[..24]));
        await Sender.Send(new InviteMemberCommand(_founder, created.Value, _secondEmail, OrganizationRole.Owner));
        await Sender.Send(new AcceptInvitationsCommand(_second, _secondEmail));

        // Both have been owners for a long time.
        await DbContext.Database.ExecuteSqlAsync(
            $"UPDATE organizations.organization_members SET owner_since_utc = NULL WHERE organization_id = {created.Value}");
        DbContext.ChangeTracker.Clear();

        return created.Value;
    }

    private async Task<OrganizationMemberResponse?> MemberAsync(Guid actorId, Guid organizationId, string email)
    {
        // The job works in its own scope: read what is in the database, not what this scope remembers.
        DbContext.ChangeTracker.Clear();

        return (await Sender.Send(new GetOrganizationQuery(actorId, organizationId))).Value.Members.SingleOrDefault(m => m.Email == email);
    }

    private async Task RunJobAsync()
    {
        ApplyOwnerExitsJob job = ActivatorUtilities.CreateInstance<ApplyOwnerExitsJob>(Factory.Services);
        await job.Execute(Substitute.For<IJobExecutionContext>(), CancellationToken.None);
    }

    [Fact]
    public async Task RemovingAnOwner_IsAnnouncedToEveryOwner_AndAppliedByTheJobWhenDue()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await CreateWithTwoOwnersAsync();
        Guid founderMember = (await MemberAsync(_second, organizationId, _founderEmail))!.MemberId;

        Result<MemberChangeResponse> removal = await Sender.Send(new RemoveMemberCommand(_second, organizationId, founderMember));
        IReadOnlyList<EmailMessage> mails = await Factory.Emails.WaitForAsync(_name, "An owner is about to lose access", 2);
        await RunJobAsync();
        OrganizationMemberResponse? waiting = await MemberAsync(_second, organizationId, _founderEmail);

        await DbContext.Database.ExecuteSqlAsync(
            $"UPDATE organizations.organization_members SET owner_exit_at_utc = now() - interval '1 minute' WHERE id = {founderMember}");
        await RunJobAsync();
        OrganizationMemberResponse? gone = await MemberAsync(_second, organizationId, _founderEmail);

        removal.Value.EffectiveAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddHours(24), TimeSpan.FromMinutes(5));
        mails.Select(m => m.To).Should().BeEquivalentTo(_founderEmail, _secondEmail);
        waiting!.OwnerExit.Should().NotBeNull();
        waiting.Role.Should().Be(nameof(OrganizationRole.Owner));
        gone.Should().BeNull();
    }

    [Fact]
    public async Task TheOwnerUnderAttack_CanCancel_ButStrangersCannot()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await CreateWithTwoOwnersAsync();
        Guid founderMember = (await MemberAsync(_second, organizationId, _founderEmail))!.MemberId;
        await Sender.Send(new RemoveMemberCommand(_second, organizationId, founderMember));

        Result stranger = await Sender.Send(new CancelOwnerExitCommand(Guid.CreateVersion7(), organizationId, founderMember));
        Result owner = await Sender.Send(new CancelOwnerExitCommand(_founder, organizationId, founderMember));

        stranger.Error.Should().Be(OrganizationErrors.AccessDenied);
        owner.IsSuccess.Should().BeTrue();
        (await MemberAsync(_founder, organizationId, _founderEmail))!.OwnerExit.Should().BeNull();
        (await Factory.Emails.WaitForAsync(_name, "The change of an owner was cancelled", 2)).Should().HaveCount(2);
    }

    [Fact]
    public async Task AnInvitation_IsAnnouncedToTheOwners_NotToTheInvitedAddress()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await CreateWithTwoOwnersAsync();
        string invited = $"stranger-{Guid.NewGuid():N}@evently.test";

        await Sender.Send(new InviteMemberCommand(_founder, organizationId, invited, OrganizationRole.Manager));

        // One email for the second owner's own invitation (to the founder), two for this one.
        IReadOnlyList<EmailMessage> mails = await Factory.Emails.WaitForAsync(_name, "Somebody was invited to your team", 3);
        mails.Should().NotContain(m => m.To == invited);
        mails.Where(m => m.TextBody.Contains(invited, StringComparison.Ordinal)).Select(m => m.To)
            .Should().BeEquivalentTo(_founderEmail, _secondEmail);
    }

    [Fact]
    public async Task ANewBillingEmail_IsAnnouncedToTheOldAddressToo()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await CreateWithTwoOwnersAsync();
        UpdateSellerProfileCommand Profile(string billingEmail) => new(
            _founder, organizationId, SellerEntityType.Business, "Test Promotions GmbH", "DE", "DE123456789",
            "Teststraße 1, 10115 Berlin", billingEmail, VatRegistered: true);
        await Sender.Send(Profile("old-billing@evently.test"));

        await Sender.Send(Profile("new-billing@evently.test"));

        IReadOnlyList<EmailMessage> mails = await Factory.Emails.WaitForAsync(_name, "Your billing email changed", 4);
        mails.Select(m => m.To).Should().BeEquivalentTo(_founderEmail, _secondEmail, "old-billing@evently.test", "new-billing@evently.test");
        mails.Should().OnlyContain(m => !m.TextBody.Contains("new-billing@", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ANewGateway_IsAnnouncedToEveryOwner_WithTheMomentItTakesOver()
    {
        await CleanDatabaseAsync();
        Guid organizationId = await CreateWithTwoOwnersAsync();
        DateTime now = DateTime.UtcNow;

        await Sender.Send(new AlertPaymentConnectionChangedCommand(organizationId, Alert: 0, "PayOS", now.AddHours(24), now));

        IReadOnlyList<EmailMessage> mails =
            await Factory.Emails.WaitForAsync(_name, "Your ticket money is about to go to another account", 2);
        mails.Select(m => m.To).Should().BeEquivalentTo(_founderEmail, _secondEmail);
        mails.Should().OnlyContain(m => m.TextBody.Contains("/payments", StringComparison.Ordinal));
    }
}
