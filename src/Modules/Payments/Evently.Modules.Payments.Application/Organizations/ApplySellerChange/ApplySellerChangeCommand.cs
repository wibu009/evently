using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Organizations;

namespace Evently.Modules.Payments.Application.Organizations.ApplySellerChange;

public sealed record ApplySellerChangeCommand(SellerSnapshot Seller, DateTime ChangedAtUtc) : ICommand;

internal sealed class ApplySellerChangeCommandHandler(ISellerStore sellerStore)
    : ICommandHandler<ApplySellerChangeCommand>
{
    public async Task<Result> Handle(ApplySellerChangeCommand request, CancellationToken cancellationToken)
    {
        await sellerStore.ApplyAsync(request.Seller, request.ChangedAtUtc, cancellationToken);

        return Result.Success();
    }
}
