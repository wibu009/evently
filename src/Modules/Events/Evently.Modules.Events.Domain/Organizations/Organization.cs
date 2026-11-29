using System.Text.RegularExpressions;
using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Organizations;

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

    public string Name { get; private set; }

    /// <summary>Public handle used in organizer profile URLs.</summary>
    public string Slug { get; private set; }

    public string? Description { get; private set; }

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

    /// <summary>
    /// Sets the seller of record. Changing the legal identity (type, name, country, tax number, VAT status) is for
    /// owners only and voids the accepted agreement: the new legal person must accept it themselves. Finance members
    /// may only correct the address and billing email.
    /// </summary>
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

        Seller = profile;
        SellerUpdatedAtUtc = utcNow;

        RaiseDomainEvent(new OrganizationSellerChangedDomainEvent(Id));

        return Result.Success();
    }

    /// <summary>
    /// An owner accepts the marketplace terms on behalf of the seller of record. The caller states which version and
    /// text (SHA-256) it showed; anything but the current text is refused. Returns the permanent acceptance record.
    /// </summary>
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

        // The trading name is printed next to the legal seller on receipts and statements.
        if (renamed && Seller is not null)
        {
            RaiseDomainEvent(new OrganizationSellerChangedDomainEvent(Id));
        }

        return Result.Success();
    }

    public Result<OrganizationMember> Invite(string email, OrganizationRole role, DateTime utcNow)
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

        return member;
    }

    /// <summary>Binds pending invitations for this verified email to the signed-in user.</summary>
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

    public Result ChangeRole(Guid memberId, OrganizationRole role)
    {
        OrganizationMember? member = _members.Find(m => m.Id == memberId);
        if (member is null)
        {
            return Result.Failure(OrganizationErrors.MemberNotFound(memberId));
        }

        if (member.Role == OrganizationRole.Owner && role != OrganizationRole.Owner && OwnerCount() == 1)
        {
            return Result.Failure(OrganizationErrors.LastOwner);
        }

        member.ChangeRole(role);

        if (member.UserId is { } userId)
        {
            RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(Id, userId, role, isMember: true));
        }

        return Result.Success();
    }

    public Result RemoveMember(Guid memberId)
    {
        OrganizationMember? member = _members.Find(m => m.Id == memberId);
        if (member is null)
        {
            return Result.Failure(OrganizationErrors.MemberNotFound(memberId));
        }

        if (member.Role == OrganizationRole.Owner && OwnerCount() == 1)
        {
            return Result.Failure(OrganizationErrors.LastOwner);
        }

        _members.Remove(member);

        if (member.UserId is { } userId)
        {
            RaiseDomainEvent(new OrganizationMembershipChangedDomainEvent(Id, userId, member.Role, isMember: false));
        }

        return Result.Success();
    }

    public OrganizationRole? RoleOf(Guid userId) => _members.Find(m => m.UserId == userId)?.Role;

    public const int MaxStatusReasonLength = 500;

    public const int MaxVerificationNoteLength = 1000;

    /// <summary>An owner asks Evently to verify the organization and lift the sales limits.</summary>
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

        return Result.Success();
    }

    /// <summary>Evently staff checked the organizer: the unverified limits no longer apply.</summary>
    public Result Verify(DateTime utcNow)
    {
        if (Status == OrganizationStatus.Suspended)
        {
            return Result.Failure(OrganizationErrors.Suspended);
        }

        return ChangeStatus(OrganizationStatus.Verified, reason: null, utcNow);
    }

    /// <summary>Stops publishing and sales immediately. Tickets already sold stay valid at the door.</summary>
    public Result Suspend(string reason, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > MaxStatusReasonLength)
        {
            return Result.Failure(OrganizationErrors.InvalidStatusReason(MaxStatusReasonLength));
        }

        return ChangeStatus(OrganizationStatus.Suspended, reason.Trim(), utcNow);
    }

    /// <summary>Lifts a suspension; the organization goes back to unverified until staff verify it again.</summary>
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

        // Staff decided (verified or suspended): the pending request is answered.
        VerificationRequestedAtUtc = null;
        VerificationRequestNote = null;

        RaiseDomainEvent(new OrganizationStatusChangedDomainEvent(Id, status));

        return Result.Success();
    }

    private int OwnerCount() => _members.Count(m => m.Role == OrganizationRole.Owner && m.UserId is not null);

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
