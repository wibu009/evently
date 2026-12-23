using Evently.Common.Application.Email;
using Evently.Common.Infrastructure.Email;
using Dapper;
using Evently.Common.Application.Authentication;
using Evently.Common.Application.Authorization;
using Evently.Common.Application.Caching;
using Evently.Common.Application.Clock;
using Evently.Common.Application.Data;
using Evently.Common.Application.EventBus;
using Evently.Common.Infrastructure.Authentication;
using Evently.Common.Infrastructure.Authorization;
using Evently.Common.Infrastructure.Caching;
using Evently.Common.Infrastructure.Clock;
using Evently.Common.Infrastructure.Configuration;
using Evently.Common.Infrastructure.Data;
using Evently.Common.Infrastructure.EventBus;
using Evently.Common.Infrastructure.Outbox;
using MassTransit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoDB.Driver.Core.Extensions.DiagnosticSources;
using Npgsql;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Quartz;
using StackExchange.Redis;

namespace Evently.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    /// <param name="surface">
    /// The Console host gets the database and nothing else: no message bus, document store, shared cache or scheduler, so it
    /// needs (and can leak) none of their credentials.
    /// </param>
    public static void AddInfrastructure(
        this IServiceCollection services,
        string serviceName,
        IConfiguration configuration,
        HostSurface surface = HostSurface.Marketplace)
    {
        services.AddSingleton(new HostIdentity(surface));

        #region Clock

        services.TryAddSingleton<IDateTimeProvider, DateTimeProvider>();

        #endregion

        #region Data

        string writeDatabaseConnectionString = configuration.GetConnectionStringOrThrow("writedb");
        
        NpgsqlDataSource npgsqlDataSource = new NpgsqlDataSourceBuilder(writeDatabaseConnectionString).Build();
        services.TryAddSingleton(npgsqlDataSource);

        services.AddScoped<IDbConnectionFactory, DbConnectionFactory>();
        
        SqlMapper.AddTypeHandler(new GenericArrayHandler<string>());
        
        if (surface == HostSurface.Marketplace)
        {
            string readDatabaseConnectionString = configuration.GetConnectionStringOrThrow("readdatabase");

            var mongoClientSettings = MongoClientSettings.FromConnectionString(readDatabaseConnectionString);

            mongoClientSettings.ClusterConfigurator = c => c.Subscribe(
                new DiagnosticsActivityEventSubscriber(
                    new InstrumentationOptions()
                    {
                        CaptureCommandText = true,
                    }));
        
#pragma warning disable CA2000
            services.AddSingleton<IMongoClient>(new MongoClient(mongoClientSettings));
#pragma warning restore CA2000
        }
        
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));

        #endregion

        #region Caching

        if (surface == HostSurface.Marketplace)
        {
            string redisConnectionString = configuration.GetConnectionStringOrThrow("cache");

            try
            {
                IConnectionMultiplexer connectionMultiplexer = ConnectionMultiplexer.Connect(redisConnectionString);
                services.AddStackExchangeRedisCache(options => 
                    options.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer));
            }
            catch
            {
                services.AddDistributedMemoryCache();
            }
        }

        services.AddHybridCache();
        
        services.TryAddSingleton<ICacheService, CacheService>();

        #endregion
        
        #region Outbox
        
        services.TryAddSingleton<InsertOutboxMessagesInterceptor>();
        
        #endregion
        
        #region EventBus
        
        if (surface == HostSurface.Marketplace)
        {
            var rabbitMqSettings = new RabbitMqSettings(configuration.GetConnectionStringOrThrow("queue"));

            services.AddMassTransit(configure =>
            {
                configure.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(
                    prefix: serviceName.ToLowerInvariant().Replace(".", "-"),
                    includeNamespace: false));
                configure.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(new Uri(rabbitMqSettings.Host), h =>
                    {
                        h.Username(rabbitMqSettings.Username);
                        h.Password(rabbitMqSettings.Password);
                    });
                    cfg.ConfigureEndpoints(context);
                });
            });
        
            services.TryAddSingleton<IEventBus, EventBus.EventBus>();
        }
        else
        {
            services.TryAddSingleton<IEventBus, UnavailableEventBus>();
        }
        
        #endregion

        #region Authentication

        services.AddAuthorization();
        services.AddAuthentication().AddJwtBearer();
        services.AddHttpContextAccessor();

        services.ConfigureOptions<JwtBearerConfigureOptions>();

        services.AddScoped<ICurrentActor, CurrentActor>();

        #endregion

        #region Authorization

        // Staff are not marketplace users: the Console host brings its own transformation (staff realm, lock list).
        if (surface == HostSurface.Marketplace)
        {
            services.AddTransient<IClaimsTransformation, CustomClaimsTransformation>();
        }

        services.AddTransient<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddTransient<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, StepUpAuthorizationHandler>();
        services.AddSingleton<IAuthorizationHandler, ClientAppAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, StepUpAuthorizationResultHandler>();

        #endregion

        #region Email

        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection("Email:Smtp")).ValidateOnStart();
        if (!string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]))
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }

        #endregion

        #region Background Jobs

        // Outbox, inbox and expiry jobs belong to the host that owns the module; a second process must not compete for them.
        if (surface == HostSurface.Marketplace)
        {
            services.AddQuartz();
            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
        }

        #endregion

        #region  OpenTelemetry

        services
            .AddOpenTelemetry()
            .ConfigureResource(resourceBuilder => resourceBuilder.AddService(serviceName))
            .WithTracing(tracingBuilder =>
            {
                tracingBuilder
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation()
                    .AddNpgsql()
                    .AddSource(MassTransit.Logging.DiagnosticHeaders.DefaultListenerName)
                    .AddSource("MongoDB.Driver.Core.Extensions.DiagnosticSources");

                if (surface == HostSurface.Marketplace)
                {
                    tracingBuilder.AddRedisInstrumentation();
                }

                tracingBuilder.AddOtlpExporter();
            });

        #endregion
    }
}
