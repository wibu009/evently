using Evently.Common.Application.Messaging;

namespace Evently.Modules.Organizations.Application.Organizations.ChangeOrganizationStatus;

public enum OrganizationStatusAction
{
    Verify,
    Suspend,
    Reinstate
}

/// <summary>Evently staff verify, suspend or reinstate an organization (Console).</summary>
public sealed record ChangeOrganizationStatusCommand(
    Guid StaffId,
    Guid OrganizationId,
    OrganizationStatusAction Action,
    string? Reason) : ICommand;
