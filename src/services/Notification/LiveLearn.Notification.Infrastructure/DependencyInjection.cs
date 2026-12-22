using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Infrastructure.Configuration;
using LiveLearn.Notification.Infrastructure.Messaging;
using LiveLearn.Notification.Infrastructure.Messaging.Consumers;
using LiveLearn.Notification.Infrastructure.Persistence;
using LiveLearn.Notification.Infrastructure.Projections;
using LiveLearn.Notification.Infrastructure.Repositories;
using LiveLearn.Notification.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure;

public static class DependencyInjectionExtensions
{
    private const string NotificationsCollectionName = "notifications";

    private const string CourseEnrollmentsCollectionName = "course_enrollments";

    private const string CourseTitlesCollectionName = "course_titles";

    // The API maps its SignalR hub under this path.
    private const string HubsPath = "/hubs";

    public static IServiceCollection AddNotificationInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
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
            // Browsers can't set headers on a WebSocket, so the SignalR client sends the token as access_token.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken) && context.Request.Path.StartsWithSegments(HubsPath))
                        context.Token = accessToken;

                    return Task.CompletedTask;
                },
            };
        });
        services.AddAuthorization();

        var mongoDbOptions = configuration.GetRequiredSection(MongoDbOptions.SectionName).Get<MongoDbOptions>()
            ?? throw new InvalidOperationException("MongoDb options not defined");

        MongoClassMaps.Register();
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoDbOptions.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(mongoDbOptions.DatabaseName));
        services.AddSingleton(sp =>
        {
            var collection = sp.GetRequiredService<IMongoDatabase>().GetCollection<UserNotification>(NotificationsCollectionName);
            UserNotificationRepository.CreateIndexes(collection);
            return collection;
        });
        services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();
        services.AddSingleton(sp =>
        {
            var collection = sp.GetRequiredService<IMongoDatabase>().GetCollection<CourseEnrollment>(CourseEnrollmentsCollectionName);
            CourseEnrollmentProjection.CreateIndexes(collection);
            return collection;
        });
        services.AddSingleton(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<CourseTitle>(CourseTitlesCollectionName));
        services.AddScoped<CourseEnrollmentProjection>();
        services.AddScoped<CourseTitleProjection>();
        services.AddScoped<ICourseEnrolleeReader, CourseEnrolleeReader>();
        services.AddScoped<ICourseTitleLookup, CourseTitleLookup>();
        services.AddScoped<MongoOutboxWriter>();
        services.AddScoped<IEventBus, MassTransitEventBus>();

        var rabbitMQOptions = configuration.GetRequiredSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>()
            ?? throw new InvalidOperationException("RabbitMQOptions options not defined");

        services.AddMassTransit(x =>
        {
            x.AddConsumer<EnrollmentActivatedConsumer, EnrollmentActivatedConsumerDefinition>();
            x.AddConsumer<EnrollmentRevokedConsumer, EnrollmentRevokedConsumerDefinition>();
            x.AddConsumer<EnrollmentSnapshotConsumer, EnrollmentSnapshotConsumerDefinition>();
            x.AddConsumer<CoursePublishedConsumer, CoursePublishedConsumerDefinition>();
            x.AddConsumer<CourseTitleChangedConsumer, CourseTitleChangedConsumerDefinition>();
            x.AddConsumer<LiveStreamStartedConsumer, LiveStreamStartedConsumerDefinition>();
            x.AddConsumer<OrderSettledConsumer, OrderSettledConsumerDefinition>();
            x.AddConsumer<OrderCancelledConsumer, OrderCancelledConsumerDefinition>();
            x.AddConsumer<TutorPayoutAccountStatusChangedConsumer, TutorPayoutAccountStatusChangedConsumerDefinition>();
            x.AddConsumer<TutorTransferCompletedConsumer, TutorTransferCompletedConsumerDefinition>();
            x.AddConsumer<PayoutRunAbortedConsumer, PayoutRunAbortedConsumerDefinition>();
            x.AddConsumer<CertificateIssuedConsumer, CertificateIssuedConsumerDefinition>();

            // A user's connections may be on any instance, so each one gets every new notification on its own queue,
            // deleted when it stops. The notification is already stored, so there's no inbox or retry, and a failed push
            // is dropped rather than left in an _error queue that would outlive the instance (the client reloads the list
            // on reconnect).
            var pushEndpoint = $"notification-push-{Guid.NewGuid():N}";
            x.AddConsumer<UserNotificationCreatedPushConsumer>().Endpoint(e =>
            {
                e.Name = pushEndpoint;
                e.Temporary = true;
            });
            x.AddConfigureEndpointsCallback((name, cfg) =>
            {
                if (name != pushEndpoint) return;
                cfg.DiscardFaultedMessages();
                cfg.DiscardSkippedMessages();
            });
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("notification", false));

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMQOptions.Host, rabbitMQOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMQOptions.Username);
                    h.Password(rabbitMQOptions.Password);
                });
                cfg.ConfigureEndpoints(context);
            });

            // Consumer endpoints opt in with UseMongoDbOutbox: the inbox dedupes redeliveries by MessageId.
            x.AddMongoDbOutbox(o =>
            {
                o.ClientFactory(sp => sp.GetRequiredService<IMongoClient>());
                o.DatabaseFactory(sp => sp.GetRequiredService<IMongoDatabase>());
            });
        });

        // Query handlers live here (they read Mongo directly).
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks()
            .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>());

        return services;
    }
}
