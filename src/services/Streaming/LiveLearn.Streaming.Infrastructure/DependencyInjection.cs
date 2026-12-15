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
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure;


public static class DependencyInjectionExtensions
{
    private const string VideosCollectionName = "videos";

    public static IServiceCollection AddStreamingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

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

        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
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
            .Validate(o => !string.IsNullOrWhiteSpace(o.PublicKey), "WatchTicket:PublicKey is not configured")
            .ValidateOnStart();
        services.AddSingleton<IWatchTicketValidator, JwtWatchTicketValidator>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        return services;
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
