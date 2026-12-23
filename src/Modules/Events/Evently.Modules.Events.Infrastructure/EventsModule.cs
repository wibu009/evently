using Evently.Common.Application.Auditing;
using Evently.Common.Infrastructure.Auditing;
using System.Reflection;
using Evently.Common.Application.Authorization;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Application;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Infrastructure.Outbox;
using Evently.Common.Infrastructure.Scheduling;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Events.Application.Abstractions.Data;
using Evently.Modules.Events.Application.Abstractions.Events;
using Evently.Modules.Events.Application.Abstractions.Organizations;
using Evently.Modules.Events.Application.Abstractions.Payments;
using Evently.Modules.Events.Domain.Categories;
using Evently.Modules.Events.Domain.Events;
using Evently.Modules.Events.Domain.Moderation;
using Evently.Modules.Events.Domain.Organizations;
using Evently.Modules.Events.Domain.TicketTypes;
using Evently.Modules.Events.Infrastructure.Categories;
using Evently.Modules.Events.Infrastructure.Database;
using Evently.Modules.Events.Infrastructure.Events;
using Evently.Modules.Events.Infrastructure.Inbox;
using Evently.Modules.Events.Infrastructure.Moderation;
using Evently.Modules.Events.Infrastructure.Organizations;
using Evently.Modules.Events.Infrastructure.Outbox;
using Evently.Modules.Events.Infrastructure.Payments;
using Evently.Modules.Events.Infrastructure.TicketTypes;
using Evently.Modules.Events.Presentation.Events;
using MassTransit.Configuration;
using MassTransit.RedisIntegration.Saga;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Evently.Modules.Events.Infrastructure;

public static class EventsModule
{
    /// <param name="surface">
    /// On the Console host only the staff endpoints and what their handlers need are registered: consumers, sagas and jobs
    /// stay with the host that owns the module, which also processes the outbox rows a staff command writes.
    /// </param>
    public static void AddEventsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        HostSurface surface = HostSurface.Marketplace)
    {
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddPresentation(configuration, surface);
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        #region Database

        string writeDatabaseConnectionString = configuration.GetConnectionStringOrThrow("writedb");

        services.AddDbContext<EventsDbContext>((sp, options) => options
            .UseNpgsql(
                writeDatabaseConnectionString,
                npgsqlOptionsAction => npgsqlOptionsAction
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Events))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));
        
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<EventsDbContext>());

        #endregion

        #region Events

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IEventImageRepository, EventImageRepository>();
        services.AddScoped<IEventRevisionRepository, EventRevisionRepository>();
        services.AddScoped<IEventRevisionRecorder, EventRevisionRecorder>();

        #endregion

        #region Moderation

        services.AddScoped<IModerationReportRepository, ModerationReportRepository>();

        #endregion

        #region Ticket Types

        services.AddScoped<ITicketTypeRepository, TicketTypeRepository>();

        #endregion

        #region Payment connections (replica of the Payments module)

        services.AddScoped<IPaymentConnectionReplicaStore, PaymentConnectionReplicaStore>();
        services.AddScoped<PaidTicketGate>();
        services.Configure<EventPaymentsOptions>(configuration.GetSection("Events:Payments"));

        #endregion

        #region Categories

        services.AddScoped<ICategoryRepository, CategoryRepository>();

        services.AddScoped<IOrganizationReplicaStore, OrganizationReplicaStore>();
        services.AddScoped<IOrganizationAccessReader, OrganizationAccessReader>();
        
        #endregion
        
        #region Outbox

        services.Configure<OutboxOptions>(configuration.GetSection("Events:Outbox"));
        services.AddRecurringJob<ProcessOutboxJob>(sp => sp.GetRequiredService<IOptions<OutboxOptions>>().Value.IntervalInSeconds);

        #endregion
        
        #region Inbox

        services.Configure<InboxOptions>(configuration.GetSection("Events:Inbox"));
        services.AddRecurringJob<ProcessInboxJob>(sp => sp.GetRequiredService<IOptions<InboxOptions>>().Value.IntervalInSeconds);

        #endregion
    }
    
    private static void AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.Load("Evently.Modules.Events.Application");
            
        services.AddApplicationFromAssembly(applicationAssembly);

        // Tenant isolation for every organizer request (see IOrganizationRequest).
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(OrganizationAccessBehavior<,>));
        services.AddScoped<IOrganizationSalesSnapshotReader, OrganizationSalesSnapshotReader>();
        services.AddAuditLog(AuditLogs.Events, Schemas.Events);

        Type[] domainEventHandlers = applicationAssembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IDomainEventHandler)))
            .ToArray();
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

    private static void AddPresentation(this IServiceCollection services, IConfiguration configuration, HostSurface surface)
    {
        var presentationAssembly = Assembly.Load("Evently.Modules.Events.Presentation");

        services.AddEndpointsFromAssembly(presentationAssembly, surface);

        if (surface == HostSurface.Console)
        {
            return;
        }

        string redisConnectionString = configuration.GetConnectionStringOrThrow("cache");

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
            
            ISagaRegistrationConfigurator<CancelEventState>? cancelEventSagaConfig = cfg.AddSagaStateMachine<CancelEventSaga, CancelEventState>();

            try
            {
                ConnectionMultiplexer.Connect(redisConnectionString);
                cancelEventSagaConfig.RedisRepository(redisConnectionString);
            }
            catch
            {
                cancelEventSagaConfig.InMemoryRepository();
            }
        });
        
        Type[] integrationEventHandlers = [.. presentationAssembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))];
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
