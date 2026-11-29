using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;

namespace Evently.Modules.Ticketing.Application.Organizations.ApplySellerChange;

public sealed record ApplySellerChangeCommand(SellerSnapshot Seller, DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplySellerChangeCommandHandler(ISellerStore store) : ICommandHandler<ApplySellerChangeCommand>
{
    public async Task<Result> Handle(ApplySellerChangeCommand request, CancellationToken cancellationToken)
    {
        await store.ApplyAsync(request.Seller, request.ChangedAtUtc, cancellationToken);

        return Result.Success();
    }
}
