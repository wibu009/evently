using Evently.Common.Domain.Organizations;
using Evently.Common.Domain;

namespace Evently.Modules.Events.Domain.Organizations;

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

    public static readonly Error Suspended = Error.Problem("Organizations.Suspended", "This organization is suspended");

    /// <summary>Returned for any request outside the caller's organizations — indistinguishable from not found.</summary>
    public static readonly Error NotSuspended = Error.Conflict("Organizations.NotSuspended", "The organization is not suspended");

    public static Error InvalidStatusReason(int max) =>
        Error.Problem("Organizations.InvalidStatusReason", $"Give a reason of at most {max} characters");

    public static readonly Error UnverifiedLiveEventLimit = Error.Problem(
        "Organizations.UnverifiedLiveEventLimit",
        $"Unverified organizations can have at most {UnverifiedOrganizationLimits.MaxLiveEvents} events on sale. Ask Evently to verify your organization.");

    public static readonly Error UnverifiedCapacityLimit = Error.Problem(
        "Organizations.UnverifiedCapacityLimit",
        $"Unverified organizations can sell at most {UnverifiedOrganizationLimits.MaxCapacityPerEvent} tickets per event. Ask Evently to verify your organization.");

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

    public static readonly Error SellerNotReady = Error.Problem(
        "Organizations.SellerNotReady",
        "Paid tickets need the seller's legal details and the accepted seller agreement (Studio → Legal & tax)");

    public static readonly Error AccessDenied = OrganizationAccess.Denied;
}
