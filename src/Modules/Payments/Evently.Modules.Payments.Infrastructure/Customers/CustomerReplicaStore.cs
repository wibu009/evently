using System.Data.Common;
using Dapper;
using Evently.Common.Application.Data;
using Evently.Modules.Payments.Application.Abstractions.Customers;
using Evently.Modules.Payments.Domain.Customers;

namespace Evently.Modules.Payments.Infrastructure.Customers;

internal sealed class CustomerReplicaStore(IDbConnectionFactory dbConnectionFactory) : ICustomerReplicaStore
{
    public async Task UpsertAsync(Guid customerId, string email, string firstName, string lastName, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO payments.customers (id, email, first_name, last_name)
            VALUES (@Id, @Email, @FirstName, @LastName)
            ON CONFLICT (id) DO UPDATE
            SET email = EXCLUDED.email, first_name = EXCLUDED.first_name, last_name = EXCLUDED.last_name
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { Id = customerId, Email = email, FirstName = firstName, LastName = lastName },
            cancellationToken: cancellationToken));
    }

    public async Task UpdateProfileAsync(Guid customerId, string firstName, string lastName, CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE payments.customers
            SET first_name = @FirstName, last_name = @LastName
            WHERE id = @Id
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { Id = customerId, FirstName = firstName, LastName = lastName },
            cancellationToken: cancellationToken));
    }

    public async Task<CustomerReplica?> GetAsync(Guid customerId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT id AS Id, email AS Email, first_name AS FirstName, last_name AS LastName
            FROM payments.customers
            WHERE id = @Id
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<CustomerReplica>(new CommandDefinition(
            sql,
            new { Id = customerId },
            cancellationToken: cancellationToken));
    }
}
