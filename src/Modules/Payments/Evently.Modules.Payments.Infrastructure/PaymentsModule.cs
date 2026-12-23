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
using Evently.Modules.Payments.Application.Abstractions.Customers;
using Evently.Modules.Payments.Application.Abstractions.Data;
using Evently.Modules.Payments.Application.Abstractions.Events;
using Evently.Modules.Payments.Application.Abstractions.Organizations;
using Evently.Modules.Payments.Domain.Payments;
using Evently.Modules.Payments.Infrastructure.Authorization;
using Evently.Modules.Payments.Infrastructure.Customers;
using Evently.Modules.Payments.Infrastructure.Database;
using Evently.Modules.Payments.Infrastructure.Events;
using Evently.Modules.Payments.Infrastructure.Inbox;
using Evently.Modules.Payments.Infrastructure.Organizations;
using Evently.Modules.Payments.Infrastructure.Outbox;
using Evently.Modules.Payments.Infrastructure.Payments;
using Evently.Modules.Users.IntegrationEvents.Users;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Payments.Infrastructure;

public static class PaymentsModule
{
    public static void AddPaymentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddPresentation();
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string writeDatabaseConnectionString = configuration.GetConnectionStringOrThrow("writedb");

        services.AddDbContext<PaymentsDbContext>((sp, options) => options
            .UseNpgsql(
                writeDatabaseConnectionString,
                npgsqlOptionsAction => npgsqlOptionsAction
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Payments))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PaymentsDbContext>());

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddPayments(configuration);

        services.AddScoped<IOrganizationAccessReader, OrganizationAccessReader>();
        services.AddScoped<IOrganizationMembershipStore, OrganizationMembershipStore>();
        services.AddScoped<IOrganizationStatusStore, OrganizationStatusStore>();
        services.AddScoped<ISellerStore, SellerStore>();
        services.AddScoped<ICustomerReplicaStore, CustomerReplicaStore>();
        services.AddScoped<IEventSaleWindowStore, EventSaleWindowStore>();

        services.AddAuditLog(AuditLogs.Payments, Schemas.Payments);
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(OrganizationAccessBehavior<,>));

        services.Configure<OutboxOptions>(configuration.GetSection("Payments:Outbox"));
        services.AddRecurringJob<ProcessOutboxJob>(sp => sp.GetRequiredService<IOptions<OutboxOptions>>().Value.IntervalInSeconds);

        services.Configure<InboxOptions>(configuration.GetSection("Payments:Inbox"));
        services.AddRecurringJob<ProcessInboxJob>(sp => sp.GetRequiredService<IOptions<InboxOptions>>().Value.IntervalInSeconds);

        services.AddScoped<IPermissionService, PermissionService>();
    }

    private static void AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.Load("Evently.Modules.Payments.Application");

        services.AddApplicationFromAssembly(applicationAssembly);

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

    private static void AddPresentation(this IServiceCollection services)
    {
        var presentationAssembly = Assembly.Load("Evently.Modules.Payments.Presentation");

        services.AddEndpointsFromAssembly(presentationAssembly);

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

            cfg.AddRequestClient<GetUserPermissionsRequest>();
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
