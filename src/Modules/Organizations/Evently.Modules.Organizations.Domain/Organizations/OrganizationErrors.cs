using Evently.Common.Domain;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Organizations.Domain.Organizations;

public static class OrganizationErrors
{
    public static Error NotFound(Guid organizationId) =>
        Error.NotFound("Organizations.NotFound", $"Organization with id {organizationId} not found");

    public static Error MemberNotFound(Guid memberId) =>
        Error.NotFound("Organizations.MemberNotFound", $"Member {memberId} not found");

    public static Error InvalidName(int max) =>
        Error.Problem("Organizations.InvalidName", $"The organization name is required and at most {max} characters");

    public static readonly Error InvalidSlug = Error.Problem(
        "Organizations.InvalidSlug",
        "The handle must be 3-40 lowercase letters, digits or dashes, starting and ending with a letter or digit");

    public static readonly Error SlugTaken = Error.Conflict("Organizations.SlugTaken", "That handle is already taken");

    public static readonly Error InvalidEmail = Error.Problem("Organizations.InvalidEmail", "Enter a valid email address");

    public static readonly Error AlreadyMember = Error.Conflict("Organizations.AlreadyMember", "This person is already a member or invited");

    public static Error TooManyMembers(int max) => Error.Problem("Organizations.TooManyMembers", $"An organization can have at most {max} members");

    public static readonly Error LastOwner = Error.Conflict("Organizations.LastOwner", "An organization must keep at least one owner");

    public static Error OwnerTooNew(int days) => Error.Conflict(
        "Organizations.OwnerTooNew",
        $"You became an owner less than {days} days ago, so you cannot remove or demote an owner who was here before you");

    public static readonly Error Suspended = Error.Problem("Organizations.Suspended", "This organization is suspended");

    public static readonly Error NotSuspended = Error.Conflict("Organizations.NotSuspended", "The organization is not suspended");

    public static Error InvalidStatusReason(int max) =>
        Error.Problem("Organizations.InvalidStatusReason", $"Give a reason of at most {max} characters");

    public static readonly Error VerificationAlreadyRequested = Error.Conflict(
        "Organizations.VerificationAlreadyRequested",
        "Evently already has your verification request and will reply by email");

    public static readonly Error AlreadyVerified = Error.Conflict("Organizations.AlreadyVerified", "This organization is already verified");

    public static Error InvalidVerificationNote(int max) =>
        Error.Problem("Organizations.InvalidVerificationNote", $"Keep the note to at most {max} characters");

    public static Error InvalidSellerProfile(string detail) => Error.Problem("Organizations.InvalidSellerProfile", detail);

    public static readonly Error SellerProfileMissing = Error.Problem(
        "Organizations.SellerProfileMissing",
        "Add the seller's legal details before accepting the seller agreement");

    public static readonly Error SellerAgreementOutdated = Error.Conflict(
        "Organizations.SellerAgreementOutdated",
        "The seller agreement changed. Reload it and accept the current version");

    public static readonly Error SellerIdentityOwnersOnly = Error.Problem(
        "Organizations.SellerIdentityOwnersOnly",
        "Only an owner can change the seller's legal identity (type, name, country, tax number, VAT status)");

    public static readonly Error IdentityBlocked = Error.Problem(
        "Organizations.IdentityBlocked",
        "This legal identity or account has been blocked from operating on Evently due to prior policy or legal violations");

    public static readonly Error InvalidDesign = Error.Problem(
        "Organizations.InvalidDesign",
        "Unknown organization page layout, typeface, texture, or style option");

    public static readonly Error InvalidWebsiteUrl = Error.Problem(
        "Organizations.InvalidWebsiteUrl",
        "The website URL must be an absolute http(s) URL of at most 500 characters");

    public static Error InvalidLocation(int max) => Error.Problem(
        "Organizations.InvalidLocation",
        $"The location can be at most {max} characters and cannot contain control characters");

    public static readonly Error AccessDenied = OrganizationAccess.Denied;
}
