using Evently.Common.Application.Messaging;
using MediatR;

namespace Evently.Modules.Events.Application.Events.GetEvent;

/// <param name="EventId">The event.</param>
/// <param name="PublicOnly">True for anonymous reads: drafts are reported as not found.</param>
public sealed record GetEventQuery(Guid EventId, bool PublicOnly = false) : IQuery<EventResponse>;
