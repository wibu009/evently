using System.Text.RegularExpressions;
using Evently.Common.Domain;
using Evently.Common.Domain.Design;
using Evently.Common.Domain.Organizations;

#pragma warning disable CA1054 // Organization landing URLs are stored as validated strings by design.

namespace Evently.Modules.Organizations.Domain.Organizations;

/// <summary>
/// A seller on the platform — a promoter, venue, club or company. Owns its events and its
/// revenue; Evently only takes the platform fee.
/// </summary>
public sealed partial class Organization : Entity
{
    public const int MaxNameLength = 120;
    public const int MaxMembers = 100;

    private readonly List<OrganizationMember> _members = [];

    private Organization()
    {
    }

    public Guid Id { get; private init; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Public handle used in organizer profile URLs.</summary>
    public string Slug { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public EventPageLayout Layout { get; private set; }

    public EventTypeface Typeface { get; private set; }

    public EventTexture Texture { get; private set; }

    public EventSurfaceStyle SurfaceStyle { get; private set; }

    public EventCornerStyle CornerStyle { get; private set; }

    public EventOrnamentStyle OrnamentStyle { get; private set; }

    public EventHeadlineStyle HeadlineStyle { get; private set; }

    public OrganizationEventListStyle EventListStyle { get; private set; }

    public string? AccentColor { get; private set; }

    public string? BackgroundColor { get; private set; }

    public string? ForegroundColor { get; private set; }

    public string? DarkAccentColor { get; private set; }

    public string? DarkBackgroundColor { get; private set; }

    public string? DarkForegroundColor { get; private set; }

    public string? Tagline { get; private set; }

    public string? HeroBannerUrl { get; private set; }

    public string? LogoUrl { get; private set; }

    public string? WebsiteUrl { get; private set; }

    public string? Location { get; private set; }

    public OrganizationStatus Status { get; private set; }

    /// <summary>Why staff suspended the organization (shown to its owners).</summary>
    public string? StatusReason { get; private set; }

    public DateTime? StatusChangedAtUtc { get; private set; }

    /// <summary>When an owner asked Evently to verify the organization; cleared once staff decide.</summary>
    public DateTime? VerificationRequestedAtUtc { get; private set; }

    /// <summary>What the owner told staff with the request (links, past events, expected sales).</summary>
    public string? VerificationRequestNote { get; private set; }

    public DateTime CreatedAtUtc { get; private init; }

    /// <summary>The seller of record's legal identity; required before paid tickets go on sale.</summary>
    public SellerProfile? Seller { get; private set; }

    public DateTime? SellerUpdatedAtUtc { get; private set; }

    /// <summary>Version of the seller agreement an owner accepted, with who, when and from where.</summary>
    public string? SellerAgreementVersion { get; private set; }

    public DateTime? SellerAgreementAcceptedAtUtc { get; private set; }

    public Guid? SellerAgreementAcceptedBy { get; private set; }

    public string? SellerAgreementAcceptedFromIp { get; private set; }

    /// <summary>Paid tickets need a legal seller and the current agreement. Free events never do.</summary>
    public bool CanSellPaidTickets => Seller is not null && SellerAgreementVersion == SellerAgreement.CurrentVersion;

    public IReadOnlyCollection<OrganizationMember> Members => [.. _members];

    public Result UpdateSeller(SellerProfile profile, OrganizationRole actorRole, DateTime utcNow)
    {
        bool identityChanged = Seller is null || !Seller.SameIdentityAs(profile);
        if (identityChanged && actorRole != OrganizationRole.Owner)
        {
            return Result.Failure(OrganizationErrors.SellerIdentityOwnersOnly);
        }

        if (identityChanged && Seller is not null)
        {
            SellerAgreementVersion = null;
            SellerAgreementAcceptedAtUtc = null;
            SellerAgreementAcceptedBy = null;
            SellerAgreementAcceptedFromIp = null;
        }

        string? previousBillingEmail = Seller?.BillingEmail;

        Seller = profile;
        SellerUpdatedAtUtc = utcNow;

        if (previousBillingEmail is not null && !string.Equals(previousBillingEmail, profile.BillingEmail, StringComparison.OrdinalIgnoreCase))
        {
            RaiseDomainEvent(new OrganizationBillingEmailChangedDomainEvent(Id, previousBillingEmail, profile.BillingEmail));
        }

        RaiseDomainEvent(new OrganizationSellerChangedDomainEvent(Id));

        return Result.Success();
    }

    public Result<SellerAgreementAcceptance> AcceptSellerAgreement(
        string version,
        string? textSha256,
        Guid acceptedBy,
        string? ipAddress,
        string? userAgent,
        DateTime utcNow)
    {
        if (Seller is null)
        {
            return Result.Failure<SellerAgreementAcceptance>(OrganizationErrors.SellerProfileMissing);
        }

        if (!string.Equals(version, SellerAgreement.CurrentVersion, StringComparison.Ordinal) ||
            !string.Equals(textSha256, SellerAgreement.TextSha256, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<SellerAgreementAcceptance>(OrganizationErrors.SellerAgreementOutdated);
        }

        var acceptance = SellerAgreementAcceptance.Record(Id, Seller, acceptedBy, ipAddress, userAgent, utcNow);

        SellerAgreementVersion = version;
        SellerAgreementAcceptedAtUtc = utcNow;
        SellerAgreementAcceptedBy = acceptedBy;
        SellerAgreementAcceptedFromIp = acceptance.ClientIp;

        RaiseDomainEvent(new OrganizationSellerChangedDomainEvent(Id));
        RaiseDomainEvent(new OrganizationSellerAgreementAcceptedDomainEvent(acceptance.Id, Id));

        return acceptance;
    }

    public static Result<Organization> Create(string name, string slug, Guid founderUserId, string founderEmail, DateTime utcNow)
    {
        Result validated = Validate(name, slug);
        if (validated.IsFailure)
        {
            return Result.Failure<Organization>(validated.Error);
        }

        var organization = new Organization
        {
            Id = Guid.CreateVersion7(),
            Name = name.Trim(),
            Slug = slug.Trim().ToLowerInvariant(),
            Status = OrganizationStatus.Unverified,
            CreatedAtUtc = utcNow
        };

        var founder = OrganizationMember.Founder(organization.Id, founderUserId, NormalizeEmail(founderEmail), utcNow);
        organization._members.Add(founder);

        organization.RaiseDomainEvent(new OrganizationCreatedDomainEvent(organization.Id));
        organization.RaiseDomainEvent(new OrganizationProfileChangedDomainEvent(organization.Id));
        organization.RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(organization.Id, founderUserId, founder.Role, isMember: true));

        return organization;
    }

    public Result UpdateProfile(string name, string? description)
    {
        Result validated = Validate(name, Slug);
        if (validated.IsFailure)
        {
            return validated;
        }

        bool renamed = Name != name.Trim();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        RaiseDomainEvent(new OrganizationProfileChangedDomainEvent(Id));

        if (renamed && Seller is not null)
        {
            RaiseDomainEvent(new OrganizationSellerChangedDomainEvent(Id));
        }

        return Result.Success();
    }

    public Result UpdateAppearance(OrganizationPageDesign design)
    {
        if (Status == OrganizationStatus.Suspended)
        {
            return Result.Failure(OrganizationErrors.Suspended);
        }

        Result<OrganizationPageDesign> normalized = design.Normalize();
        if (normalized.IsFailure)
        {
            return normalized;
        }

        EventPageDesign page = normalized.Value.Page;
        Layout = page.Layout;
        Typeface = page.Typeface;
        Texture = page.Texture;
        SurfaceStyle = page.SurfaceStyle;
        CornerStyle = page.CornerStyle;
        OrnamentStyle = page.OrnamentStyle;
        HeadlineStyle = page.HeadlineStyle;
        EventListStyle = normalized.Value.EventListStyle;
        AccentColor = page.AccentColor;
        BackgroundColor = page.BackgroundColor;
        ForegroundColor = page.ForegroundColor;
        DarkAccentColor = page.DarkAccentColor;
        DarkBackgroundColor = page.DarkBackgroundColor;
        DarkForegroundColor = page.DarkForegroundColor;
        Tagline = page.Tagline;
        HeroBannerUrl = page.HeroBannerUrl;
        LogoUrl = normalized.Value.LogoUrl;
        WebsiteUrl = normalized.Value.WebsiteUrl;
        Location = normalized.Value.Location;

        RaiseDomainEvent(new OrganizationProfileChangedDomainEvent(Id));

        return Result.Success();
    }

    public Result<OrganizationMember> Invite(string email, OrganizationRole role, Guid actorUserId, DateTime utcNow)
    {
        string normalized = NormalizeEmail(email);
        if (!EmailPattern().IsMatch(normalized))
        {
            return Result.Failure<OrganizationMember>(OrganizationErrors.InvalidEmail);
        }

        if (_members.Exists(m => m.Email == normalized))
        {
            return Result.Failure<OrganizationMember>(OrganizationErrors.AlreadyMember);
        }

        if (_members.Count >= MaxMembers)
        {
            return Result.Failure<OrganizationMember>(OrganizationErrors.TooManyMembers(MaxMembers));
        }

        var member = OrganizationMember.Invite(Id, normalized, role, utcNow);
        _members.Add(member);

        RaiseDomainEvent(new OrganizationMemberInvitedDomainEvent(Id, member.Id, normalized, role));
        RaiseDomainEvent(new OrganizationTeamChangedDomainEvent(Id, TeamChange.Invited, normalized, role, actorUserId, effectiveAtUtc: null));

        return member;
    }

    public bool AcceptInvitation(Guid userId, string verifiedEmail, DateTime utcNow)
    {
        OrganizationMember? invitation = _members.Find(m => m.UserId is null && m.Email == NormalizeEmail(verifiedEmail));
        if (invitation is null || _members.Exists(m => m.UserId == userId))
        {
            return false;
        }

        invitation.Accept(userId, utcNow);
        RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(Id, userId, invitation.Role, isMember: true));

        return true;
    }

    /// <summary>Taking the owner role away waits this long, so the other owners, who get an email, can stop it.</summary>
    public const int OwnerExitDelayHours = 24;

    /// <summary>How long an owner counts as new: a more senior owner can remove them at once, and they cannot remove a senior one.</summary>
    public const int NewOwnerDays = 7;

    public Result<MemberChange> ChangeRole(Guid memberId, OrganizationRole role, Guid actorUserId, DateTime utcNow)
    {
        OrganizationMember? member = _members.Find(m => m.Id == memberId);
        if (member is null)
        {
            return Result.Failure<MemberChange>(OrganizationErrors.MemberNotFound(memberId));
        }

        if (member.Role == role)
        {
            return MemberChange.Now;
        }

        if (member.IsActiveOwner)
        {
            return EndOwnership(member, role, actorUserId, utcNow);
        }

        ApplyRole(member, role, actorUserId, utcNow);

        return MemberChange.Now;
    }

    public Result<MemberChange> RemoveMember(Guid memberId, Guid actorUserId, DateTime utcNow)
    {
        OrganizationMember? member = _members.Find(m => m.Id == memberId);
        if (member is null)
        {
            return Result.Failure<MemberChange>(OrganizationErrors.MemberNotFound(memberId));
        }

        if (member.IsActiveOwner)
        {
            return EndOwnership(member, role: null, actorUserId, utcNow);
        }

        Remove(member, actorUserId);

        return MemberChange.Now;
    }

    /// <summary>Any owner can stop a scheduled removal or demotion of an owner.</summary>
    public Result CancelOwnerExit(Guid memberId, Guid actorUserId)
    {
        OrganizationMember? member = _members.Find(m => m.Id == memberId);
        if (member?.OwnerExitAtUtc is null)
        {
            return Result.Failure(OrganizationErrors.MemberNotFound(memberId));
        }

        member.CancelOwnerExit();
        RaiseDomainEvent(new OrganizationTeamChangedDomainEvent(Id, TeamChange.OwnerExitCancelled, member.Email, member.Role, actorUserId, effectiveAtUtc: null));

        return Result.Success();
    }

    /// <summary>Carries out the scheduled changes whose time has come. The last owner always stays.</summary>
    public void ApplyDueOwnerExits(DateTime utcNow)
    {
        foreach (OrganizationMember member in _members.Where(m => m.OwnerExitAtUtc <= utcNow).OrderBy(m => m.OwnerExitAtUtc).ToList())
        {
            Guid requestedBy = member.OwnerExitRequestedBy ?? Guid.Empty;

            if (OwnerCount() == 1)
            {
                member.CancelOwnerExit();
            }
            else if (member.OwnerExitRole is { } role)
            {
                ApplyRole(member, role, requestedBy, utcNow);
            }
            else
            {
                Remove(member, requestedBy);
            }
        }
    }

    /// <summary>
    /// A stolen owner account must not be able to lock the real owners out: an owner loses the role only after a waiting
    /// period, and a new owner cannot start that against somebody who was there before them. Undoing a new owner is immediate.
    /// </summary>
    private Result<MemberChange> EndOwnership(OrganizationMember member, OrganizationRole? role, Guid actorUserId, DateTime utcNow)
    {
        if (OwnerCount() == 1)
        {
            return Result.Failure<MemberChange>(OrganizationErrors.LastOwner);
        }

        DateTime targetSince = member.OwnerSinceUtc ?? DateTime.MinValue;
        DateTime actorSince = _members.Find(m => m.UserId == actorUserId) is { IsActiveOwner: true } actor
            ? actor.OwnerSinceUtc ?? DateTime.MinValue
            : DateTime.MaxValue;
        DateTime newSince = utcNow.AddDays(-NewOwnerDays);

        if (actorSince > targetSince && actorSince > newSince)
        {
            return Result.Failure<MemberChange>(OrganizationErrors.OwnerTooNew(NewOwnerDays));
        }

        if (actorSince < targetSince && targetSince > newSince)
        {
            if (role is { } newRole)
            {
                ApplyRole(member, newRole, actorUserId, utcNow);
            }
            else
            {
                Remove(member, actorUserId);
            }

            return MemberChange.Now;
        }

        if (member.OwnerExitAtUtc is { } planned && member.OwnerExitRole == role)
        {
            return new MemberChange(planned);
        }

        DateTime effectiveAt = utcNow.AddHours(OwnerExitDelayHours);
        member.ScheduleOwnerExit(role, actorUserId, effectiveAt);
        RaiseDomainEvent(new OrganizationTeamChangedDomainEvent(Id, TeamChange.OwnerExitScheduled, member.Email, role, actorUserId, effectiveAt));

        return new MemberChange(effectiveAt);
    }

    private void ApplyRole(OrganizationMember member, OrganizationRole role, Guid actorUserId, DateTime utcNow)
    {
        member.ChangeRole(role, utcNow);

        if (member.UserId is { } userId)
        {
            RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(Id, userId, role, isMember: true));
        }

        RaiseDomainEvent(new OrganizationTeamChangedDomainEvent(Id, TeamChange.RoleChanged, member.Email, role, actorUserId, effectiveAtUtc: null));
    }

    private void Remove(OrganizationMember member, Guid actorUserId)
    {
        _members.Remove(member);

        if (member.UserId is { } userId)
        {
            RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(Id, userId, member.Role, isMember: false));
        }

        RaiseDomainEvent(new OrganizationTeamChangedDomainEvent(Id, TeamChange.Removed, member.Email, member.Role, actorUserId, effectiveAtUtc: null));
    }

    public OrganizationRole? RoleOf(Guid userId) => _members.Find(m => m.UserId == userId)?.Role;

    public const int MaxStatusReasonLength = 500;

    public const int MaxVerificationNoteLength = 1000;

    public Result RequestVerification(string? note, DateTime utcNow)
    {
        if (Status == OrganizationStatus.Suspended)
        {
            return Result.Failure(OrganizationErrors.Suspended);
        }

        if (Status == OrganizationStatus.Verified)
        {
            return Result.Failure(OrganizationErrors.AlreadyVerified);
        }

        if (VerificationRequestedAtUtc is not null)
        {
            return Result.Failure(OrganizationErrors.VerificationAlreadyRequested);
        }

        string? trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed is { Length: > MaxVerificationNoteLength })
        {
            return Result.Failure(OrganizationErrors.InvalidVerificationNote(MaxVerificationNoteLength));
        }

        VerificationRequestedAtUtc = utcNow;
        VerificationRequestNote = trimmed;

        RaiseDomainEvent(new OrganizationProfileChangedDomainEvent(Id));

        return Result.Success();
    }

    public Result Verify(DateTime utcNow)
    {
        if (Status == OrganizationStatus.Suspended)
        {
            return Result.Failure(OrganizationErrors.Suspended);
        }

        return ChangeStatus(OrganizationStatus.Verified, reason: null, utcNow);
    }

    public Result Suspend(string reason, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > MaxStatusReasonLength)
        {
            return Result.Failure(OrganizationErrors.InvalidStatusReason(MaxStatusReasonLength));
        }

        return ChangeStatus(OrganizationStatus.Suspended, reason.Trim(), utcNow);
    }

    public Result Reinstate(DateTime utcNow) =>
        Status != OrganizationStatus.Suspended
            ? Result.Failure(OrganizationErrors.NotSuspended)
            : ChangeStatus(OrganizationStatus.Unverified, reason: null, utcNow);

    private Result ChangeStatus(OrganizationStatus status, string? reason, DateTime utcNow)
    {
        if (Status == status && StatusReason == reason)
        {
            return Result.Success();
        }

        Status = status;
        StatusReason = reason;
        StatusChangedAtUtc = utcNow;

        VerificationRequestedAtUtc = null;
        VerificationRequestNote = null;

        RaiseDomainEvent(new OrganizationStatusChangedDomainEvent(Id, status));
        RaiseDomainEvent(new OrganizationProfileChangedDomainEvent(Id));

        return Result.Success();
    }

    private int OwnerCount() => _members.Count(m => m.IsActiveOwner);

    private static Result Validate(string name, string slug)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxNameLength)
        {
            return Result.Failure(OrganizationErrors.InvalidName(MaxNameLength));
        }

        if (!SlugPattern().IsMatch(slug.Trim().ToLowerInvariant()))
        {
            return Result.Failure(OrganizationErrors.InvalidSlug);
        }

        return Result.Success();
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]{1,38}[a-z0-9])$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
