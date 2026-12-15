using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Infrastructure.Configuration;
using LiveLearn.Streaming.Infrastructure.Messaging;
using LiveLearn.Streaming.Infrastructure.Messaging.Consumers;
using LiveLearn.Streaming.Infrastructure.Persistence;
using LiveLearn.Streaming.Infrastructure.Repositories;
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

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        return services;
    }
}
