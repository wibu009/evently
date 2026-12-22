using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.Domain.UnitTests.Abstractions;
using FluentAssertions;

namespace Evently.Modules.Organizations.Domain.UnitTests.Organizations;

/// <summary>A stolen owner account must not be able to lock the other owners out.</summary>
public class OwnerExitTests : BaseTest
{
    private static readonly DateTime Start = new(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Founder = Guid.CreateVersion7();
    private static readonly Guid SecondOwner = Guid.CreateVersion7();

    private static Organization Create() => Organization.Create("Club", "club-night", Founder, "founder@club.test", Start).Value;

    private static OrganizationMember Join(Organization organization, Guid userId, string email, OrganizationRole role, DateTime atUtc)
    {
        OrganizationMember member = organization.Invite(email, role, Founder, atUtc).Value;
        organization.AcceptInvitation(userId, email, atUtc).Should().BeTrue();

        return member;
    }

    private static Guid MemberId(Organization organization, Guid userId) => organization.Members.Single(m => m.UserId == userId).Id;

    [Fact]
    public void RemovingAnOwner_Waits_AndHappensOnlyAfterTheDelay()
    {
        Organization organization = Create();
        Join(organization, SecondOwner, "second@club.test", OrganizationRole.Owner, Start);
        DateTime now = Start.AddDays(30);
        organization.ClearDomainEvents();

        Result<MemberChange> result = organization.RemoveMember(MemberId(organization, Founder), SecondOwner, now);

        result.Value.EffectiveAtUtc.Should().Be(now.AddHours(24));
        OrganizationTeamChangedDomainEvent alert = AssertDomainEventWasPublished<OrganizationTeamChangedDomainEvent>(organization);
        alert.Change.Should().Be(TeamChange.OwnerExitScheduled);
        alert.Role.Should().BeNull();
        organization.DomainEvents.OfType<OrganizationMembershipChangedDomainEvent>().Should().BeEmpty();

        organization.ApplyDueOwnerExits(now.AddHours(23));
        organization.RoleOf(Founder).Should().Be(OrganizationRole.Owner);

        organization.ApplyDueOwnerExits(now.AddHours(24));
        organization.RoleOf(Founder).Should().BeNull();
        AssertDomainEventWasPublished<OrganizationMembershipChangedDomainEvent>(organization).IsMember.Should().BeFalse();
    }

    [Fact]
    public void DemotingAnOwner_Waits_AndRepeatingItDoesNotMoveTheMoment()
    {
        Organization organization = Create();
        Join(organization, SecondOwner, "second@club.test", OrganizationRole.Owner, Start);
        DateTime now = Start.AddDays(30);
        Guid founder = MemberId(organization, Founder);

        organization.ChangeRole(founder, OrganizationRole.DoorStaff, SecondOwner, now);
        Result<MemberChange> again = organization.ChangeRole(founder, OrganizationRole.DoorStaff, SecondOwner, now.AddHours(5));

        again.Value.EffectiveAtUtc.Should().Be(now.AddHours(24));
        organization.RoleOf(Founder).Should().Be(OrganizationRole.Owner);
        organization.ApplyDueOwnerExits(now.AddHours(24));
        organization.RoleOf(Founder).Should().Be(OrganizationRole.DoorStaff);
    }

    [Fact]
    public void AnyOwner_CanCancel()
    {
        Organization organization = Create();
        Join(organization, SecondOwner, "second@club.test", OrganizationRole.Owner, Start);
        DateTime now = Start.AddDays(30);
        Guid founder = MemberId(organization, Founder);
        organization.RemoveMember(founder, SecondOwner, now);

        Result cancelled = organization.CancelOwnerExit(founder, Founder);
        organization.ApplyDueOwnerExits(now.AddDays(2));

        cancelled.IsSuccess.Should().BeTrue();
        organization.RoleOf(Founder).Should().Be(OrganizationRole.Owner);
        organization.CancelOwnerExit(founder, Founder).Error.Code.Should().Be("Organizations.MemberNotFound");
    }

    [Fact]
    public void ANewOwner_CannotTouchASeniorOne_ButCanBeRemovedAtOnce()
    {
        Organization organization = Create();
        DateTime now = Start.AddDays(30);
        Join(organization, SecondOwner, "accomplice@club.test", OrganizationRole.Owner, now);

        Result<MemberChange> attack = organization.RemoveMember(MemberId(organization, Founder), SecondOwner, now.AddHours(1));
        Result<MemberChange> demotion = organization.ChangeRole(MemberId(organization, Founder), OrganizationRole.Finance, SecondOwner, now.AddHours(1));
        Result<MemberChange> defence = organization.RemoveMember(MemberId(organization, SecondOwner), Founder, now.AddHours(2));

        attack.Error.Code.Should().Be("Organizations.OwnerTooNew");
        demotion.Error.Code.Should().Be("Organizations.OwnerTooNew");
        defence.Value.EffectiveAtUtc.Should().BeNull();
        organization.RoleOf(SecondOwner).Should().BeNull();
    }

    [Fact]
    public void APromotedManager_CountsAsANewOwner()
    {
        Organization organization = Create();
        Join(organization, SecondOwner, "manager@club.test", OrganizationRole.Manager, Start);
        DateTime now = Start.AddDays(30);
        organization.ChangeRole(MemberId(organization, SecondOwner), OrganizationRole.Owner, Founder, now);

        organization.RemoveMember(MemberId(organization, Founder), SecondOwner, now.AddHours(1)).Error.Code
            .Should().Be("Organizations.OwnerTooNew");
    }

    [Fact]
    public void OtherMembers_AndOpenInvitations_AreRemovedAtOnce()
    {
        Organization organization = Create();
        OrganizationMember staff = Join(organization, Guid.CreateVersion7(), "door@club.test", OrganizationRole.DoorStaff, Start);
        OrganizationMember invited = organization.Invite("later@club.test", OrganizationRole.Owner, Founder, Start).Value;

        organization.RemoveMember(staff.Id, Founder, Start).Value.EffectiveAtUtc.Should().BeNull();
        organization.RemoveMember(invited.Id, Founder, Start).Value.EffectiveAtUtc.Should().BeNull();

        organization.Members.Should().ContainSingle();
    }

    [Fact]
    public void TheLastOwner_Stays_EvenWhenEverybodyIsScheduled()
    {
        Organization organization = Create();
        organization.RemoveMember(MemberId(organization, Founder), Founder, Start).Error.Should().Be(OrganizationErrors.LastOwner);

        Join(organization, SecondOwner, "second@club.test", OrganizationRole.Owner, Start);
        DateTime now = Start.AddDays(30);
        organization.RemoveMember(MemberId(organization, Founder), SecondOwner, now);
        organization.RemoveMember(MemberId(organization, SecondOwner), Founder, now.AddMinutes(1));

        organization.ApplyDueOwnerExits(now.AddDays(3));

        organization.Members.Should().ContainSingle(m => m.Role == OrganizationRole.Owner && m.OwnerExitAtUtc == null);
    }
}
