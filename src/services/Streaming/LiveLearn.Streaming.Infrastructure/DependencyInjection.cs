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
        });
        services.AddAuthorization();

        var mongoDbOptions = configuration.GetRequiredSection(MongoDbOptions.SectionName).Get<MongoDbOptions>()
            ?? throw new InvalidOperationException("MongoDb options not defined");

        MongoClassMaps.Register();
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoDbOptions.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(mongoDbOptions.DatabaseName));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<Video>(VideosCollectionName));

        var rabbitMQOptions = configuration.GetRequiredSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>()
            ?? throw new InvalidOperationException("RabbitMQOptions options not defined");

        services.AddScoped<IEventBus, MassTransitEventBus>();
        services.AddMassTransit(x =>
        {
            x.AddConsumer<LectureVideoUploadedConsumer, LectureVideoUploadedConsumerDefinition>();
            x.AddConsumer<TranscodeVideoConsumer, TranscodeVideoConsumerDefinition>();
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

        services.AddScoped<IVideoRepository, VideoRepository>();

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
        services.AddSingleton<IWatchTicketValidator, JwtWatchTicketValidator>();

        services.AddOptions<PlaybackOptions>()
            .Bind(configuration.GetRequiredSection(PlaybackOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.PlaylistBaseUrl, UriKind.RelativeOrAbsolute, out _)
                    && o.PlaylistBaseUrl.Length > 0 && !o.PlaylistBaseUrl.EndsWith('/'),
                "Playback:PlaylistBaseUrl must be a URL without a trailing slash")
            .ValidateOnStart();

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
