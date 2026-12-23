using System.Reflection;
using Evently.Common.Application;
using Evently.Common.Application.Auditing;
using Evently.Common.Infrastructure.Auditing;
using Evently.Common.Application.Authorization;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Infrastructure.Outbox;
using Evently.Common.Infrastructure.Scheduling;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Events.IntegrationEvents.Events;
using Evently.Modules.Events.IntegrationEvents.TicketTypes;
using Evently.Modules.Ticketing.Application.Abstractions.Data;
using Evently.Modules.Ticketing.Application.Abstractions.Notifications;
using Evently.Modules.Ticketing.Application.Abstractions.Organizations;
using Evently.Modules.Ticketing.Application.Abstractions.Payments;
using Evently.Modules.Ticketing.Application.Carts;
using Evently.Modules.Ticketing.Application.Events;
using Evently.Modules.Ticketing.Application.Orders;
using Evently.Modules.Ticketing.Application.Refunds;
using Evently.Modules.Ticketing.Application.Refunds.Notifications;
using Evently.Modules.Ticketing.Domain.Customers;
using Evently.Modules.Ticketing.Domain.Events;
using Evently.Modules.Ticketing.Domain.Orders;
using Evently.Modules.Ticketing.Domain.Payments;
using Evently.Modules.Ticketing.Domain.PromoCodes;
using Evently.Modules.Ticketing.Domain.Refunds;
using Evently.Modules.Ticketing.Domain.Revenue;
using Evently.Modules.Ticketing.Application.Revenue;
using Evently.Modules.Ticketing.Application.Tickets;
using Evently.Modules.Ticketing.Application.Tickets.Transfers;
using Evently.Modules.Ticketing.Domain.Tickets;
using Evently.Modules.Ticketing.Domain.WaitingList;
using Evently.Modules.Ticketing.Infrastructure.Authorization;
using Evently.Modules.Ticketing.Infrastructure.Customers;
using Evently.Modules.Ticketing.Infrastructure.Database;
using Evently.Modules.Ticketing.Infrastructure.Events;
using Evently.Modules.Ticketing.Infrastructure.Inbox;
using Evently.Modules.Ticketing.Infrastructure.Orders;
using Evently.Modules.Ticketing.Infrastructure.Organizations;
using Evently.Modules.Ticketing.Infrastructure.Outbox;
using Evently.Modules.Ticketing.Infrastructure.Payments;
using Evently.Modules.Ticketing.Infrastructure.PromoCodes;
using Evently.Modules.Ticketing.Infrastructure.Refunds;
using Evently.Modules.Ticketing.Infrastructure.Revenue;
using Evently.Modules.Ticketing.Infrastructure.WaitingList;
using Evently.Modules.Ticketing.Infrastructure.Notifications;
using Evently.Modules.Ticketing.Infrastructure.Tickets;
using Evently.Modules.Users.IntegrationEvents.Users;
using Evently.Modules.Ticketing.Presentation.Orders.Fulfillment;
using MassTransit;
using MediatR;
using MassTransit.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Ticketing.Infrastructure;

public static class TicketingModule
{
    /// <param name="surface">
    /// On the Console host only the staff endpoints and what their handlers need are registered: consumers, sagas and jobs
    /// stay with the host that owns the module, which also processes the outbox rows a staff command writes.
    /// </param>
    public static void AddTicketingModule(
        this IServiceCollection services,
        IConfiguration configuration,
        HostSurface surface = HostSurface.Marketplace)
    {
        services.AddApplication();
        services.AddInfrastructure(configuration, surface);
        services.AddPresentation(surface);
    }
    
    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration, HostSurface surface)
    {
        #region Database

        string writeDatabaseConnectionString = configuration.GetConnectionStringOrThrow("writedb");
        
        services.AddDbContext<TicketingDbContext>((sp, options) => options
            .UseNpgsql(
                writeDatabaseConnectionString,
                npgsqlOptionsAction => npgsqlOptionsAction
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Ticketing))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));
        
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<TicketingDbContext>());

        #endregion

        #region Customer

        services.AddScoped<ICustomerRepository, CustomerRepository>();

        #endregion

        #region Events

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<ITicketTypeRepository, TicketTypeRepository>();

        #endregion

        #region Tickets
        
        services.AddScoped<ITicketRepository, TicketRepository>();
        
        #endregion

        #region Orders

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.Configure<OrdersOptions>(configuration.GetSection("Ticketing:Orders"));
        services.AddRecurringJob<ProcessOrderExpirationsJob>(sp => sp.GetRequiredService<IOptions<OrdersOptions>>().Value.ExpirationIntervalInSeconds);

        #endregion

        #region Payments (consumer replicas & HTTP client)

        services.AddScoped<IOrderPaymentReplicaStore, OrderPaymentReplicaStore>();
        services.AddScoped<IPaymentConnectionReplicaStore, PaymentConnectionReplicaStore>();
        services
            .AddOptions<TicketingPaymentsOptions>()
            .Bind(configuration.GetSection(TicketingPaymentsOptions.SectionName))
            .Validate(
                o => o.PlatformProviderKey is not null,
                $"{TicketingPaymentsOptions.SectionName}:DefaultPlatformProvider must be Fake or Stripe.")
            .ValidateOnStart();
        services.AddHttpClient<IPaymentsServiceClient, HttpPaymentsServiceClient>((sp, client) =>
        {
            TicketingPaymentsOptions options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<TicketingPaymentsOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        #endregion

        #region PromoCodes

        services.AddScoped<IPromoCodeRepository, PromoCodeRepository>();

        #endregion

        #region Organizations (tenant isolation)

        services.AddScoped<IOrganizationAccessReader, OrganizationAccessReader>();
        services.AddScoped<IOrganizationMembershipStore, OrganizationMembershipStore>();
        services.AddScoped<IOrganizationStatusStore, OrganizationStatusStore>();
        services.AddScoped<ISellerStore, SellerStore>();
        services.AddAuditLog(AuditLogs.Ticketing, Schemas.Ticketing);
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(OrganizationAccessBehavior<,>));

        #endregion

        #region Revenue (platform fee + ledger)

        services.AddScoped<IRevenueLedgerRepository, RevenueLedgerRepository>();
        services.AddScoped<ISellerFeeAccountRepository, SellerFeeAccountRepository>();
        services.AddOptions<PlatformFeeOptions>()
            .Bind(configuration.GetSection("Ticketing:PlatformFees"))
            .Validate(o => o.IsInRange(), "Ticketing:PlatformFees is out of range or names an unsupported currency")
            .Validate(
                o => !o.UsesMovedSettings(),
                "Ticketing:PlatformFees:FreeRevenueThresholdPerYear and FixedPerPaidTicket are set per currency now: use Ticketing:PlatformFees:Currencies:{code}")
            .ValidateOnStart();

        #endregion

        #region Ticket transfers

        services.AddScoped<ITicketTransferRepository, TicketTransferRepository>();

        services.AddScoped<IOrderRefundRepository, OrderRefundRepository>();

        services.AddScoped<OrderRefunder>();

        services.AddScoped<EventOrderCloser>();

        services.AddScoped<RefundNotices>();
        services.Configure<TransferOptions>(configuration.GetSection("Ticketing:Transfers"));
        services
            .AddOptions<TicketCodeOptions>()
            .Bind(configuration.GetSection("Ticketing:TicketCodes"))
            .Validate(
                o => o.ShowHoursBeforeStart is >= 1 and <= TicketCodeOptions.MaxHours,
                $"Ticketing:TicketCodes:ShowHoursBeforeStart must be between 1 and {TicketCodeOptions.MaxHours}.")
            .ValidateOnStart();

        // Evently's own legal identity on receipts and fee statements (production values come from configuration).
        services.Configure<Application.Statements.PlatformEntityOptions>(configuration.GetSection("Ticketing:Platform"));
        services.AddRecurringJob<ProcessTransferExpirationsJob>(sp => sp.GetRequiredService<IOptions<TransferOptions>>().Value.ExpirationIntervalInSeconds);

        #endregion

        #region WaitingList

        services.AddScoped<IWaitingListRepository, WaitingListRepository>();

        #endregion

        #region Notifications

        services.AddScoped<INotificationService, NotificationService>();

        #endregion

        
        #region Cart
        
        services.AddSingleton<CartService>();
        
        #endregion

        #region Outbox

        services.Configure<OutboxOptions>(configuration.GetSection("Ticketing:Outbox"));
        services.AddRecurringJob<ProcessOutboxJob>(sp => sp.GetRequiredService<IOptions<OutboxOptions>>().Value.IntervalInSeconds);

        #endregion

        #region Inbox

        services.Configure<InboxOptions>(configuration.GetSection("Ticketing:Inbox"));
        services.AddRecurringJob<ProcessInboxJob>(sp => sp.GetRequiredService<IOptions<InboxOptions>>().Value.IntervalInSeconds);

        #endregion
        
        #region Authorization

        // Asks the Users module over the bus; staff permissions never come from the marketplace.
        if (surface == HostSurface.Marketplace)
        {
            services.AddScoped<IPermissionService, PermissionService>();
        }

        #endregion
    }

    private static void AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.Load("Evently.Modules.Ticketing.Application");

        services.AddApplicationFromAssembly(applicationAssembly);

        Type[] domainEventHandlers = [.. applicationAssembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IDomainEventHandler)))];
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
        var presentationAssembly = Assembly.Load("Evently.Modules.Ticketing.Presentation");
        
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

            cfg.AddSagaStateMachine<OrderFulfillmentSaga, OrderFulfillmentState>((_, saga) =>
                    // Covers optimistic-concurrency conflicts and events that overtake OrderCreated.
                    saga.UseMessageRetry(retry => retry.Intervals(200, 1_000, 5_000, 15_000, 30_000)))
                .EntityFrameworkRepository(repository =>
                {
                    repository.ConcurrencyMode = ConcurrencyMode.Optimistic;
                    repository.ExistingDbContext<TicketingDbContext>();
                });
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
