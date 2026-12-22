using Amazon.Runtime;
using Amazon.S3;
using LiveLearn.BuildingBlocks;
using LiveLearn.Identity.Application.Repositories;
using LiveLearn.Identity.Application.Services;
using LiveLearn.Identity.Infrastructure.Authentication;
using LiveLearn.Identity.Application.Authorization;
using LiveLearn.Identity.Infrastructure.Configuration;
using LiveLearn.Identity.Infrastructure.Context;
using LiveLearn.Identity.Infrastructure.Messaging;
using LiveLearn.Identity.Infrastructure.Repositories;
using LiveLearn.Identity.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LiveLearn.Identity.Infrastructure;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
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
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.AdminPolicy, policy =>
                policy.RequireRole("Admin"));

        var connectionString = configuration.GetConnectionString("UsersDb")
            ?? throw new InvalidOperationException("Connection string 'UsersDb' is not configured.");

        services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetRequiredSection(StorageOptions.SectionName))
            .Validate(o => IsAbsoluteUrl(o.ServiceUrl) && IsAbsoluteUrl(o.PublicServiceUrl),
                "Storage:ServiceUrl and Storage:PublicServiceUrl must be absolute URLs")
            .ValidateOnStart();
        var storageOptions = configuration.GetRequiredSection(StorageOptions.SectionName).Get<StorageOptions>()
            ?? throw new InvalidOperationException("StorageOptions options not defined");

        // Server-side calls go through the internal endpoint; presigned URLs must be signed for the one the browser reaches.
        services.AddSingleton<IAmazonS3>(_ => CreateS3Client(storageOptions.ServiceUrl));
        services.AddKeyedSingleton<IAmazonS3>(MinioAvatarStorage.PublicClientKey, (_, _) => CreateS3Client(storageOptions.PublicServiceUrl));
        services.AddScoped<IAvatarStorage, MinioAvatarStorage>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton(TimeProvider.System);

        services.Configure<RabbitMQOptions>(configuration.GetSection(RabbitMQOptions.SectionName));

        var rabbitMQOptions = configuration.GetRequiredSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>()
            ?? throw new InvalidOperationException("RabbitMQOptions options not defined");

        services.AddScoped<IEventBus, MassTransitEventBus>();
        services.AddMassTransit(x =>
        {
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("identity", false));

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(rabbitMQOptions.Host, rabbitMQOptions.VirtualHost, h =>
                {
                    h.Username(rabbitMQOptions.Username);
                    h.Password(rabbitMQOptions.Password);
                });
                cfg.ConfigureEndpoints(context);
            });

            x.AddEntityFrameworkOutbox<IdentityDbContext>(o =>
            {
                o.UsePostgres();

                o.UseBusOutbox();
            });
        });

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks().AddNpgSql(connectionString);

        return services;
    }

    private static bool IsAbsoluteUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out _);

    private static AmazonS3Client CreateS3Client(string serviceUrl) => new(new AmazonS3Config
    {
        ServiceURL = serviceUrl,
        ForcePathStyle = true,
        AuthenticationRegion = "us-east-1",
        RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
        ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
    });
}
