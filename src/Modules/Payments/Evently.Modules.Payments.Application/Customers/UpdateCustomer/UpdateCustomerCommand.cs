using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Customers;

namespace Evently.Modules.Payments.Application.Customers.UpdateCustomer;

public sealed record UpdateCustomerCommand(
    Guid CustomerId,
    string FirstName,
    string LastName) : ICommand;

internal sealed class UpdateCustomerCommandHandler(ICustomerReplicaStore store)
    : ICommandHandler<UpdateCustomerCommand>
{
    public async Task<Result> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        await store.UpdateProfileAsync(request.CustomerId, request.FirstName, request.LastName, cancellationToken);

        return Result.Success();
    }
}
