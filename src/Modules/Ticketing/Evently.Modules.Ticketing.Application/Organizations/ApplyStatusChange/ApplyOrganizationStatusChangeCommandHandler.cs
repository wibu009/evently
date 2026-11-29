using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.Organizations.ApplyStatusChange;

internal sealed class ApplyOrganizationStatusChangeCommandHandler(IOrganizationStatusStore store)
    : ICommandHandler<ApplyOrganizationStatusChangeCommand>
{
    public async Task<Result> Handle(ApplyOrganizationStatusChangeCommand request, CancellationToken cancellationToken)
    {
        await store.ApplyAsync(request.OrganizationId, request.Status, request.ChangedAtUtc, cancellationToken);

        return Result.Success();
    }
}
