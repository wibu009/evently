using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Events.Application.Events.GetEvent;
using MediatR;

namespace Evently.Modules.Events.Application.Events.GetManagedEvent;

internal sealed class GetManagedEventQueryHandler(ISender sender) : IQueryHandler<GetManagedEventQuery, EventResponse>
{
    public Task<Result<EventResponse>> Handle(GetManagedEventQuery request, CancellationToken cancellationToken) =>
        sender.Send(new GetEventQuery(request.EventId), cancellationToken);
}
