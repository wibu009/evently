using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;

namespace Evently.Modules.Ticketing.Application.Organizations.ApplyStatusChange;

public sealed record ApplyOrganizationStatusChangeCommand(Guid OrganizationId, OrganizationStatus Status, DateTime ChangedAtUtc) : ICommand;
