namespace Evently.Modules.Payments.Domain.Customers;

public sealed class CustomerReplica
{
    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;
}
