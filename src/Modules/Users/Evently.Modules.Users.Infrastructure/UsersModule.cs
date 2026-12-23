using System.Reflection;
using Evently.Common.Application;
using Evently.Common.Application.Authorization;
using Evently.Common.Application.EventBus;
using Evently.Common.Application.Messaging;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Infrastructure.Outbox;
using Evently.Common.Infrastructure.Scheduling;
using Evently.Common.Presentation.Endpoints;
using Evently.Modules.Users.Application.Abstractions.Data;
using Evently.Modules.Users.Application.Abstractions.Identity;
using Evently.Modules.Users.Domain.Users;
using Evently.Modules.Users.Infrastructure.Authorization;
using Evently.Modules.Users.Infrastructure.Database;
using Evently.Modules.Users.Infrastructure.Identity;
using Evently.Modules.Users.Infrastructure.Inbox;
using Evently.Modules.Users.Infrastructure.Outbox;
using Evently.Modules.Users.Infrastructure.Users;
using Evently.Modules.Users.IntegrationEvents.Users;
using Evently.Modules.Users.Presentation.Users;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Evently.Modules.Users.Infrastructure;

public static class UsersModule
{
    /// <param name="surface">
    /// On the Console host only the staff endpoints and what their handlers need are registered: consumers, sagas and jobs
    /// stay with the host that owns the module, which also processes the outbox rows a staff command writes.
    /// </param>
    public static void AddUsersModule(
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

        services.AddDbContext<UsersDbContext>((sp, options)
            => options
                .UseNpgsql(writeDatabaseConnectionString, npgsqlOptions => npgsqlOptions
                    .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Users))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));
        
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UsersDbContext>());

        #endregion

        #region Users

        services.AddScoped<IUserRepository, UserRepository>();

        #endregion

        #region Identity
        
        if (surface == HostSurface.Console)
        {
            // The staff host holds no credential of the marketplace realm, so it can neither create nor change accounts there.
            services.AddSingleton<IIdentityProviderService, UnavailableIdentityProviderService>();
        }
        else
        {
            services
                .AddOptions<KeyCloakOptions>()
                .Bind(configuration.GetSection("Users:KeyCloak"))
                .ValidateOnStart();
            services.AddSingleton<IValidateOptions<KeyCloakOptions>, KeyCloakOptionsValidator>();

            services.AddTransient<KeyCloakAuthDelegatingHandler>();

            services.AddHttpClient<KeyCloakClient>((serviceProvider, httpClient) =>
                {
                    KeyCloakOptions keyCloakOptions = serviceProvider.GetRequiredService<IOptions<KeyCloakOptions>>().Value;
                    httpClient.BaseAddress = new Uri(keyCloakOptions.AdminUrl);
                })
                .AddHttpMessageHandler<KeyCloakAuthDelegatingHandler>();

            services.AddTransient<IIdentityProviderService, IdentityProviderService>();

            // Keycloak-hosted registration creates users outside of this module —
            // keep the Users store (roles/permissions/replicas) reconciled.
            services.AddHostedService<KeycloakUserSyncService>();
        }

        #endregion

        #region Authorization

        if (surface == HostSurface.Marketplace)
        {
            services.AddScoped<IPermissionService, PermissionService>();
        }

        #endregion

        #region Outbox

        services.Configure<OutboxOptions>(configuration.GetSection("Users:Outbox"));
        services.AddRecurringJob<ProcessOutboxJob>(sp => sp.GetRequiredService<IOptions<OutboxOptions>>().Value.IntervalInSeconds);

        #endregion

        #region Inbox
        
        services.Configure<InboxOptions>(configuration.GetSection("Users:Inbox"));
        services.AddRecurringJob<ProcessInboxJob>(sp => sp.GetRequiredService<IOptions<InboxOptions>>().Value.IntervalInSeconds);

        #endregion
    }

    private static void AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.Load("Evently.Modules.Users.Application");
            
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
        var presentationAssembly = Assembly.Load("Evently.Modules.Users.Presentation");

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
            
            Type[] consumerTypes = presentationAssembly
                .GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface)
                .Where(t => t.GetInterfaces()
                    .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IConsumer<>)))
                .ToArray();
            
            foreach (Type eventType in integrationEventTypes)
            {
                Type consumerType = typeof(IntegrationEventConsumer<>).MakeGenericType(eventType);
                cfg.AddConsumer(consumerType);
            }

            foreach (Type consumerType in consumerTypes)
            {
                cfg.AddConsumer(consumerType);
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
