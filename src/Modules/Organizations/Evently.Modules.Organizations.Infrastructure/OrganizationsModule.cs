using System.Reflection;
using Evently.Common.Application;
using Evently.Common.Application.Auditing;
using Evently.Common.Application.Authorization;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Infrastructure.Outbox;
using Evently.Common.Infrastructure.Scheduling;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Organizations.Application.Abstractions.Data;
using Evently.Modules.Organizations.Application.Abstractions.Organizations;
using Evently.Modules.Organizations.Application.Organizations.Alerts;
using Evently.Modules.Organizations.Domain.BlockedIdentities;
using Evently.Modules.Organizations.Domain.Events;
using Evently.Modules.Organizations.Domain.Organizations;
using Evently.Modules.Organizations.Infrastructure.BlockedIdentities;
using Evently.Modules.Organizations.Infrastructure.Database;
using Evently.Modules.Organizations.Infrastructure.Inbox;
using Evently.Modules.Organizations.Infrastructure.Organizations;
using Evently.Modules.Organizations.Infrastructure.Outbox;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Organizations.Infrastructure;

public static class OrganizationsModule
{
    /// <param name="surface">
    /// On the Console host only the staff endpoints and what their handlers need are registered: consumers, sagas and jobs
    /// stay with the host that owns the module, which also processes the outbox rows a staff command writes.
    /// </param>
    public static void AddOrganizationsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        HostSurface surface = HostSurface.Marketplace)
    {
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddPresentation(surface);
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string writeDatabaseConnectionString = configuration.GetConnectionStringOrThrow("writedb");

        services.AddDbContext<OrganizationsDbContext>((sp, options) => options
            .UseNpgsql(
                writeDatabaseConnectionString,
                npgsqlOptionsAction => npgsqlOptionsAction
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Organizations))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<OrganizationsDbContext>());

        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IOrganizationAccessReader, OrganizationAccessReader>();
        services.AddScoped<IOrganizationEventReplicaStore, OrganizationEventReplicaStore>();
        services.AddScoped<IBlockedIdentityRepository, BlockedIdentityRepository>();

        services.Configure<OutboxOptions>(configuration.GetSection("Organizations:Outbox"));
        services.AddRecurringJob<ProcessOutboxJob>(sp => sp.GetRequiredService<IOptions<OutboxOptions>>().Value.IntervalInSeconds);

        services.Configure<InboxOptions>(configuration.GetSection("Organizations:Inbox"));
        services.AddRecurringJob<ProcessInboxJob>(sp => sp.GetRequiredService<IOptions<InboxOptions>>().Value.IntervalInSeconds);
        services.AddRecurringJob<ApplyOwnerExitsJob>(_ => ApplyOwnerExitsJob.IntervalInSeconds);

        services.Configure<OwnerAlertOptions>(configuration.GetSection("Organizations:Alerts"));
        services.AddScoped<OwnerAlerts>();
    }

    private static void AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.Load("Evently.Modules.Organizations.Application");

        services.AddApplicationFromAssembly(applicationAssembly);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(OrganizationAccessBehavior<,>));
        services.AddAuditLog(AuditLogs.Organizations, Schemas.Organizations);

        Type[] domainEventHandlers =
        [
            .. applicationAssembly
                .GetTypes()
                .Where(t => t.IsAssignableTo(typeof(IDomainEventHandler)))
        ];
        foreach (Type domainEventHandler in domainEventHandlers)
        {
            services.TryAddScoped(domainEventHandler);

            Type domainEvent = domainEventHandler
                .GetInterfaces()
                .Single(i => i.IsGenericType)
                .GetGenericArguments()
                .Single();

            Type closedIdempotentHandler = typeof(IdempotentDomainEventHandler<>).MakeGenericType(domainEvent);

            services.Decorate(domainEventHandler, closedIdempotentHandler);
        }
    }

    private static void AddPresentation(this IServiceCollection services, HostSurface surface)
    {
        var presentationAssembly = Assembly.Load("Evently.Modules.Organizations.Presentation");

        services.AddEndpointsFromAssembly(presentationAssembly, surface);

        if (surface == HostSurface.Console)
        {
            return;
        }

        services.AddMassTransit(cfg =>
        {
            Type[] integrationEventTypes = presentationAssembly
                .GetTypes()
                .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))
                .Select(t => t.GetInterfaces()
                    .Single(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>))
                    .GetGenericArguments()
                    .Single())
                .ToArray();

            foreach (Type eventType in integrationEventTypes)
            {
                Type consumerType = typeof(IntegrationEventConsumer<>).MakeGenericType(eventType);
                cfg.AddConsumer(consumerType);
            }
        });

        Type[] integrationEventHandlers =
        [
            .. presentationAssembly
                .GetTypes()
                .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))
        ];
        foreach (Type integrationEventHandler in integrationEventHandlers)
        {
            services.TryAddScoped(integrationEventHandler);

            Type integrationEvent = integrationEventHandler
                .GetInterfaces()
                .Single(i => i.IsGenericType)
                .GetGenericArguments()
                .Single();

            Type closedIdempotentHandler =
                typeof(IdempotentIntegrationEventHandler<>).MakeGenericType(integrationEvent);

            services.Decorate(integrationEventHandler, closedIdempotentHandler);
        }
    }
}
