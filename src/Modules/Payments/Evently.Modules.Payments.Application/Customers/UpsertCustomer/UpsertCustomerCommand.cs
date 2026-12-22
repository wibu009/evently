using Evently.Common.Application.Messaging;
using Evently.Common.Domain;
using Evently.Modules.Payments.Application.Abstractions.Customers;

namespace Evently.Modules.Payments.Application.Customers.UpsertCustomer;

public sealed record UpsertCustomerCommand(
    Guid CustomerId,
    string Email,
    string FirstName,
    string LastName) : ICommand;

internal sealed class UpsertCustomerCommandHandler(ICustomerReplicaStore store)
    : ICommandHandler<UpsertCustomerCommand>
{
    public async Task<Result> Handle(UpsertCustomerCommand request, CancellationToken cancellationToken)
    {
        await store.UpsertAsync(request.CustomerId, request.Email, request.FirstName, request.LastName, cancellationToken);

        return Result.Success();
    }
}
