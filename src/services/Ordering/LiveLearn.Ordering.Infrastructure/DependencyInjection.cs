using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Configuration;
using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Application.Services;
using LiveLearn.Ordering.Infrastructure.Configuration;
using LiveLearn.Ordering.Infrastructure.Contexts;
using LiveLearn.Ordering.Infrastructure.Jobs;
using LiveLearn.Ordering.Infrastructure.Messaging;
using LiveLearn.Ordering.Infrastructure.Messaging.Consumers;
using LiveLearn.Ordering.Infrastructure.Repositories;
using LiveLearn.Ordering.Infrastructure.Sagas;
using LiveLearn.Ordering.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using StackExchange.Redis;

namespace LiveLearn.Ordering.Infrastructure;


public static class DependencyInjectionExtensions
{
    // Ordering's own Quartz queue for scheduled messages (C2): the saga timeout is sent here, never published,
    // so no other service's Quartz consumes it.
    private const string SchedulerQueueName = "ordering-quartz";

    public static IServiceCollection AddOrderingInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        services.AddSingleton(TimeProvider.System);
        services.Configure<JwtOptions>(configuration.GetSection(nameof(JwtOptions)));
        var jwtOptions = configuration.GetRequiredSection(nameof(JwtOptions)).Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT options not defined");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = jwtOptions.Authority;
            options.MetadataAddress = jwtOptions.MetadataAddress ?? throw new InvalidOperationException("Metadata address not specified");
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = !isDevelopment;
            options.TokenValidationParameters = new()
            {
                RoleClaimType = "role",
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtOptions.ValidIssuer,
                ValidAudience = jwtOptions.ValidAudience,
            };
        });
        services.AddAuthorization();

        services.Configure<RabbitMQOptions>(configuration.GetSection(RabbitMQOptions.SectionName));

        var rabbitMQOptions = configuration.GetRequiredSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>()
            ?? throw new InvalidOperationException("RabbitMQOptions options not defined");

        services.AddScoped<IEventBus, MassTransitEventBus>();
        services.AddMassTransit(x =>
        {
            x.AddConsumer<CancelOrderConsumer, CancelOrderConsumerDefinition>();
            x.AddConsumer<CourseArchivedConsumer, CourseArchivedConsumerDefinition>();
            x.AddConsumer<CoursePriceChangedConsumer, CoursePriceChangedConsumerDefinition>();
            x.AddConsumer<CoursePublishedConsumer, CoursePublishedConsumerDefinition>();
            x.AddConsumer<CourseTitleChangedConsumer, CourseTitleChangedConsumerDefinition>();
            x.AddConsumer<EnrollmentActivatedConsumer, EnrollmentActivatedConsumerDefinition>();
            x.AddConsumer<EnrollmentRevokedConsumer, EnrollmentRevokedConsumerDefinition>();
            x.AddConsumer<MarkOrderPaidConsumer, MarkOrderPaidConsumerDefinition>();
            x.AddConsumer<OrderLineRefundedConsumer, OrderLineRefundedConsumerDefinition>();
            x.AddConsumer<OrderLineRefundFailedConsumer, OrderLineRefundFailedConsumerDefinition>();
            x.AddConsumer<RecordLineEnrolledConsumer, RecordLineEnrolledConsumerDefinition>();
            x.AddConsumer<RecordLineEnrollmentFailedConsumer, RecordLineEnrollmentFailedConsumerDefinition>();
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("ordering", false));

            // Optimistic: concurrent events for one order conflict on the saga row and the definition's retry re-runs them (O8).
            x.AddSagaStateMachine<PurchaseStateMachine, PurchaseSagaState, PurchaseStateMachineDefinition>()
                .EntityFrameworkRepository(r =>
                {
                    r.ConcurrencyMode = ConcurrencyMode.Optimistic;
                    r.ExistingDbContext<WriteDbContext>();
                    r.UsePostgres();
                });

            // Quartz's schedule / cancel consumers on Ordering's own queue.
            x.AddQuartzConsumers(o => o.QueueName = SchedulerQueueName);
            x.AddMessageScheduler(new Uri($"queue:{SchedulerQueueName}"));

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMQOptions.Host, rabbitMQOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMQOptions.Username);
                    h.Password(rabbitMQOptions.Password);
                });
                cfg.UseMessageScheduler(new Uri($"queue:{SchedulerQueueName}"));
                cfg.ConfigureEndpoints(context);
            });

            x.AddEntityFrameworkOutbox<WriteDbContext>(o =>
            {
                o.UsePostgres();

                o.UseBusOutbox();
            });
        });

        var connectionString = configuration.GetConnectionString("OrderingDb")
            ?? throw new InvalidOperationException("Connection string 'OrderingDb' is not configured.");

        services.AddDbContext<WriteDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<ReadDbContext>(options =>
            options.UseNpgsql(connectionString).UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        // Store for the saga timeout and the saga cleanup job (C2). The tables come from WriteDbContext's migrations, so Quartz only
        // validates the schema and never creates it.
        services.AddQuartz(q =>
        {
            q.SchedulerName = "ordering-scheduler";
            // Clustering needs a unique instance ID per process; "AUTO" generates one.
            q.SchedulerId = "AUTO";
            q.UsePersistentStore(s =>
            {
                s.UseProperties = true;
                s.PerformSchemaValidation = true;
                s.UsePostgres(postgres =>
                {
                    postgres.ConnectionString = connectionString;
                    postgres.TablePrefix = "quartz.qrtz_";
                });
                s.UseSystemTextJsonSerializer();
                // Several Ordering instances share the store; clustering fires each trigger once.
                s.UseClustering();
            });

            q.AddJob<DeleteFinishedPurchaseSagasJob>(j => j.WithIdentity(DeleteFinishedPurchaseSagasJob.Key));
            q.AddTrigger(t => t
                .ForJob(DeleteFinishedPurchaseSagasJob.Key)
                .WithIdentity("delete-finished-purchase-sagas-daily")
                // Daily at 01:00 UTC; a run missed while every instance was down fires once on startup.
                .WithCronSchedule("0 0 1 * * ?", c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireHandlingInstructionFireAndProceed()));
        });
        services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IPurchaseSagaStore, PurchaseSagaStore>();
        services.AddScoped<ICourseProjectionLookup, CourseProjectionLookup>();
        services.AddScoped<IEnrollmentLookup, EnrollmentLookup>();
        services.AddScoped<IActiveOrderLineLookup, ActiveOrderLineLookup>();

        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string 'Redis' is not configured.");

        // AbortOnConnectFail = false: the service starts and keeps reconnecting while Redis is down —
        // only the cart depends on it, and losing a cart is acceptable (O3).
        var redisOptions = ConfigurationOptions.Parse(redisConnectionString);
        redisOptions.AbortOnConnectFail = false;
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));

        // The section is optional — CartOptions carries the O3 defaults.
        services.AddOptions<CartOptions>()
            .Bind(configuration.GetSection(CartOptions.SectionName))
            .Validate(o => o.MaxItems > 0, "Cart:MaxItems must be positive")
            .Validate(o => o.Ttl > TimeSpan.Zero, "Cart:Ttl must be positive")
            .ValidateOnStart();
        services.AddScoped<ICartStore, RedisCartStore>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks()
            .AddNpgSql(connectionString)
            .AddRedis(sp => sp.GetRequiredService<IConnectionMultiplexer>());

        return services;
    }
}
