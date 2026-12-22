using Bogus;
using Evently.Modules.Organizations.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Evently.Modules.Organizations.IntegrationTests.Abstractions;

[Collection(nameof(IntegrationTestCollection))]
#pragma warning disable CA1515
public abstract class BaseIntegrationTest : IDisposable
#pragma warning restore CA1515
{
    protected static readonly Faker Faker = new();
    private readonly IServiceScope _scope;
    protected readonly IntegrationTestWebAppFactory Factory;
    protected readonly ISender Sender;
    protected readonly OrganizationsDbContext DbContext;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _scope = factory.Services.CreateScope();
        Factory = factory;
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        DbContext = _scope.ServiceProvider.GetRequiredService<OrganizationsDbContext>();
    }

    protected async Task CleanDatabaseAsync()
    {
        await DbContext.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM organizations.inbox_message_consumers;
            DELETE FROM organizations.inbox_messages;
            DELETE FROM organizations.outbox_message_consumers;
            DELETE FROM organizations.outbox_messages;
            DELETE FROM organizations.blocked_identities;
            DELETE FROM organizations.organization_events;
            -- The acceptance history is append-only (row triggers refuse DELETE); TRUNCATE is the test reset.
            TRUNCATE organizations.organization_seller_agreements;
            DELETE FROM organizations.organization_members;
            DELETE FROM organizations.organizations;
            DELETE FROM organizations.audit_log;
            """);
    }

    public void Dispose()
    {
        _scope.Dispose();
    }
}
