using Evently.Common.Application.Messaging;

namespace Evently.Modules.Events.Application.Console.ChangeOrganizationStatus;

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
