using Evently.Common.Application.Messaging;
using Evently.Common.Domain.Organizations;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Domain.Organizations;
using MediatR;

namespace Evently.Modules.Events.Application.Events.CreateEvent;

/// <param name="Currency">Null: the usual currency of the seller's country.</param>
public sealed record CreateEventCommand(
    Guid ActorId,
    Guid OrganizationId,
    Guid CategoryId,
    string Title,
    string Description,
    string Location,
    DateTime StartAtUtc,
    DateTime? EndAtUtc,
    string? Currency = null) : ICommand<Guid>, IOrganizationScoped
{
    public OrganizationCapability RequiredCapability => OrganizationCapability.ManageEvents;
}
