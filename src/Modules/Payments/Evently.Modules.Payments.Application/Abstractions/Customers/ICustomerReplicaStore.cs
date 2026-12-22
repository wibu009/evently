using Evently.Modules.Payments.Domain.Customers;

namespace Evently.Modules.Payments.Application.Abstractions.Customers;

public interface ICustomerReplicaStore
{
    Task UpsertAsync(Guid customerId, string email, string firstName, string lastName, CancellationToken cancellationToken);

    Task UpdateProfileAsync(Guid customerId, string firstName, string lastName, CancellationToken cancellationToken);

    Task<CustomerReplica?> GetAsync(Guid customerId, CancellationToken cancellationToken);
}
