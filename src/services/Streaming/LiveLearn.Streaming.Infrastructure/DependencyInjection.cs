using System.Security.Cryptography;
using Amazon.Runtime;
using Amazon.S3;
using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Infrastructure.Configuration;
using LiveLearn.Streaming.Infrastructure.Messaging;
using LiveLearn.Streaming.Infrastructure.Messaging.Consumers;
using LiveLearn.Streaming.Infrastructure.Persistence;
using LiveLearn.Streaming.Infrastructure.Repositories;
using LiveLearn.Streaming.Infrastructure.Services;
using LiveLearn.Streaming.Infrastructure.Transcoding;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure;


public static class DependencyInjectionExtensions
{
    private const string VideosCollectionName = "videos";

    private const string LiveSessionsCollectionName = "live_sessions";

    // The API maps its SignalR hubs under this path.
    private const string HubsPath = "/hubs";

    public static IServiceCollection AddStreamingInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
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
        services.AddSingleton(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<Video>(VideosCollectionName));
        services.AddSingleton(sp =>
        {
            var collection = sp.GetRequiredService<IMongoDatabase>().GetCollection<LiveSession>(LiveSessionsCollectionName);
            LiveSessionRepository.CreateIndexes(collection);
            return collection;
        });

        var rabbitMQOptions = configuration.GetRequiredSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>()
            ?? throw new InvalidOperationException("RabbitMQOptions options not defined");

        services.AddScoped<IEventBus, MassTransitEventBus>();
        services.AddMassTransit(x =>
        {
            x.AddConsumer<LectureVideoUploadedConsumer, LectureVideoUploadedConsumerDefinition>();
            x.AddConsumer<TranscodeVideoConsumer, TranscodeVideoConsumerDefinition>();

            // A video's or a live session's clients may be connected to any instance, so each one gets every update on
            // its own queue, deleted when it stops. Nothing is stored, so there's no inbox or retry, and a failed push is dropped
            // rather than left in an _error queue that would outlive the instance. One message at a time keeps the
            // updates in order.
            var notificationEndpoint = $"streaming-notifications-{Guid.NewGuid():N}";
            void NotificationEndpoint(IEndpointRegistrationConfigurator e)
            {
                e.Name = notificationEndpoint;
                e.Temporary = true;
                e.ConcurrentMessageLimit = 1;
            }
            x.AddConsumer<VideoProgressNotificationConsumer>().Endpoint(NotificationEndpoint);
            x.AddConsumer<VideoReadyNotificationConsumer>().Endpoint(NotificationEndpoint);
            x.AddConsumer<VideoFailedNotificationConsumer>().Endpoint(NotificationEndpoint);
            x.AddConsumer<LiveChatMessageNotificationConsumer>().Endpoint(NotificationEndpoint);
            x.AddConsumer<LiveSessionEndedNotificationConsumer>().Endpoint(NotificationEndpoint);
            x.AddConfigureEndpointsCallback((name, cfg) =>
            {
                if (name != notificationEndpoint) return;
                cfg.DiscardFaultedMessages();
                cfg.DiscardSkippedMessages();
            });
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("streaming", false));

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMQOptions.Host, rabbitMQOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMQOptions.Username);
                    h.Password(rabbitMQOptions.Password);
                });
                cfg.ConfigureEndpoints(context);
            });

            x.AddMongoDbOutbox(o =>
            {
                o.ClientFactory(sp => sp.GetRequiredService<IMongoClient>());
                o.DatabaseFactory(sp => sp.GetRequiredService<IMongoDatabase>());

                o.UseBusOutbox();
            });
        });

        services.AddScoped<MongoOutboxWriter>();
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<ILiveSessionRepository, LiveSessionRepository>();

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetRequiredSection(StorageOptions.SectionName))
            .Validate(o => IsAbsoluteUrl(o.ServiceUrl) && IsAbsoluteUrl(o.PublicServiceUrl),
                "Storage:ServiceUrl and Storage:PublicServiceUrl must be absolute URLs")
            .Validate(o => !string.IsNullOrWhiteSpace(o.RawVideosBucket) && !string.IsNullOrWhiteSpace(o.HlsBucket),
                "Storage buckets are not configured")
            .ValidateOnStart();
        var storageOptions = configuration.GetRequiredSection(StorageOptions.SectionName).Get<StorageOptions>()
            ?? throw new InvalidOperationException("StorageOptions options not defined");

        // Transfers go through the internal endpoint; presigned URLs must be signed for the one the browser reaches.
        services.AddSingleton<IAmazonS3>(_ => CreateS3Client(storageOptions.ServiceUrl));
        services.AddKeyedSingleton<IAmazonS3>(MinioStorageService.PublicClientKey, (_, _) => CreateS3Client(storageOptions.PublicServiceUrl));
        services.AddSingleton<IStorageService, MinioStorageService>();

        services.AddSingleton<ITranscodeQueue, InMemoryTranscodeQueue>();
        services.AddSingleton<FfmpegTranscoder>();
        services.AddHostedService<TranscodingWorker>();

        services.AddOptions<WatchTicketOptions>()
            .Bind(configuration.GetRequiredSection(WatchTicketOptions.SectionName))
            .Validate(o => IsEcPublicKey(o.PublicKey), "WatchTicket:PublicKey is not a base64 SubjectPublicKeyInfo EC key")
            .ValidateOnStart();
        services.AddSingleton<JwtVideoTicketValidator>();
        services.AddSingleton<IWatchTicketValidator>(sp => sp.GetRequiredService<JwtVideoTicketValidator>());
        services.AddSingleton<IVideoProgressTicketValidator>(sp => sp.GetRequiredService<JwtVideoTicketValidator>());
        services.AddSingleton<ILiveTicketValidator>(sp => sp.GetRequiredService<JwtVideoTicketValidator>());

        services.AddOptions<PlaybackOptions>()
            .Bind(configuration.GetRequiredSection(PlaybackOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.PlaylistBaseUrl, UriKind.RelativeOrAbsolute, out _)
                    && o.PlaylistBaseUrl.Length > 0 && !o.PlaylistBaseUrl.EndsWith('/'),
                "Playback:PlaylistBaseUrl must be a URL without a trailing slash")
            .ValidateOnStart();

        services.AddOptions<LiveStreamOptions>()
            .Bind(configuration.GetRequiredSection(LiveStreamOptions.SectionName))
            .Validate(o => IsAbsoluteUrl(o.RtmpServerUrl) && !o.RtmpServerUrl.EndsWith('/'),
                "LiveStream:RtmpServerUrl must be an absolute URL without a trailing slash")
            .Validate(o => Uri.TryCreate(o.HlsBaseUrl, UriKind.RelativeOrAbsolute, out _)
                    && o.HlsBaseUrl.Length > 0 && !o.HlsBaseUrl.EndsWith('/'),
                "LiveStream:HlsBaseUrl must be a URL without a trailing slash")
            .ValidateOnStart();
        services.AddSingleton<ILiveStreamUrls, LiveStreamUrls>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks()
            .AddMongoDb(sp => sp.GetRequiredService<IMongoClient>());

        return services;
    }

    private static bool IsAbsoluteUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out _);

    // A malformed key would otherwise only fail on the first stream-url request.
    private static bool IsEcPublicKey(string publicKey)
    {
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    private static AmazonS3Client CreateS3Client(string serviceUrl) => new(new AmazonS3Config
    {
        ServiceURL = serviceUrl,
        ForcePathStyle = true,
        AuthenticationRegion = "us-east-1",
        RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
        ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
    });
}
