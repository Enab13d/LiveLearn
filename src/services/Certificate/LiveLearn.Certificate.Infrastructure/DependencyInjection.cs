using Amazon.Runtime;
using Amazon.S3;
using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Repositories;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Infrastructure.Configuration;
using LiveLearn.Certificate.Infrastructure.Contexts;
using LiveLearn.Certificate.Infrastructure.Messaging;
using LiveLearn.Certificate.Infrastructure.Messaging.Consumers;
using LiveLearn.Certificate.Infrastructure.Repositories;
using LiveLearn.Certificate.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace LiveLearn.Certificate.Infrastructure;


public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddCertificateInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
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
            x.AddConsumer<CourseCompletedConsumer, CourseCompletedConsumerDefinition>();
            x.AddConsumer<CoursePublishedConsumer, CoursePublishedConsumerDefinition>();
            x.AddConsumer<CourseTitleChangedConsumer, CourseTitleChangedConsumerDefinition>();
            x.AddConsumer<UserProfileChangedConsumer, UserProfileChangedConsumerDefinition>();
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("certificate", false));
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMQOptions.Host, rabbitMQOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMQOptions.Username);
                    h.Password(rabbitMQOptions.Password);
                });
                cfg.ConfigureEndpoints(context);
            });

            x.AddEntityFrameworkOutbox<WriteDbContext>(o =>
            {
                o.UsePostgres();

                o.UseBusOutbox();
            });
        });

        var connectionString = configuration.GetConnectionString("CertificateDb")
            ?? throw new InvalidOperationException("Connection string 'CertificateDb' is not configured.");

        services.AddDbContext<WriteDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<ReadDbContext>(options =>
            options.UseNpgsql(connectionString).UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICertificateRepository, CertificateRepository>();
        services.AddScoped<ICertificateDetailsLookup, CertificateDetailsLookup>();

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetRequiredSection(StorageOptions.SectionName))
            .Validate(o => IsAbsoluteUrl(o.ServiceUrl) && IsAbsoluteUrl(o.PublicServiceUrl),
                "Storage:ServiceUrl and Storage:PublicServiceUrl must be absolute URLs")
            .Validate(o => !string.IsNullOrWhiteSpace(o.CertificatesBucket), "Storage:CertificatesBucket is not configured")
            .ValidateOnStart();
        var storageOptions = configuration.GetRequiredSection(StorageOptions.SectionName).Get<StorageOptions>()
            ?? throw new InvalidOperationException("StorageOptions options not defined");

        // Credentials come from AWS_ACCESS_KEY_ID / AWS_SECRET_ACCESS_KEY (compose override), as in Catalog.
        // Uploads go through the internal endpoint; presigned URLs must be signed for the one the browser reaches.
        services.AddSingleton<IAmazonS3>(_ => CreateS3Client(storageOptions.ServiceUrl));
        services.AddKeyedSingleton<IAmazonS3>(S3CertificateStorage.PublicClientKey, (_, _) => CreateS3Client(storageOptions.PublicServiceUrl));
        services.AddScoped<ICertificateStorage, S3CertificateStorage>();

        // Community license: free below USD 1M annual revenue (approved by the author).
        QuestPDF.Settings.License = LicenseType.Community;
        services.AddSingleton<IPdfGenerator, QuestPdfGenerator>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks().AddNpgSql(connectionString);

        return services;
    }

    private static bool IsAbsoluteUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out _);

    private static AmazonS3Client CreateS3Client(string serviceUrl) => new(new AmazonS3Config
    {
        ServiceURL = serviceUrl,
        ForcePathStyle = true,
        AuthenticationRegion = "us-east-1",
        RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
        ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
    });
}
