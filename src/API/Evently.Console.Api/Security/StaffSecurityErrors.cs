using Evently.Common.Domain;

namespace Evently.Console.Api.Security;

internal static class StaffSecurityErrors
{
    public static readonly Error ReasonRequired = Error.Problem(
        "Console.ReasonRequired",
        "Write why you need this personal data (10 to 500 characters)");

    public static readonly Error InvalidResource = Error.Problem(
        "Console.InvalidResource",
        "The request does not say exactly which record is accessed");

    public static readonly Error ApprovalRequired = Error.Conflict(
        "Console.ApprovalRequired",
        "Another member of staff has to approve this export first");

    public static readonly Error UnknownScope = Error.Problem(
        "Console.UnknownScope",
        "There is no export with this name");

    public static readonly Error ApprovalNotFound = Error.NotFound(
        "Console.ApprovalNotFound",
        "The request does not exist, has expired or was already decided");

    public static readonly Error OwnApproval = Error.Conflict(
        "Console.OwnApproval",
        "You cannot decide on your own request");

    public static readonly Error StaffNotFound = Error.NotFound(
        "Console.StaffNotFound",
        "The staff account was not found");

    public static readonly Error OwnUnlock = Error.Conflict(
        "Console.OwnUnlock",
        "You cannot unlock your own account");
}
