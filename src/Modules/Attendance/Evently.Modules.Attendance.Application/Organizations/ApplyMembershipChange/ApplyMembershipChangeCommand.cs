using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Attendance.Application.Organizations.ApplyMembershipChange;

public sealed record ApplyMembershipChangeCommand(
    Guid OrganizationId,
    Guid UserId,
    OrganizationRole Role,
    bool IsMember,
    DateTime ChangedAtUtc) : ICommand;
