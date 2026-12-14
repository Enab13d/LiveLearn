using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Configuration;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Infrastructure.Configuration;
using LiveLearn.Payment.Infrastructure.Contexts;
using LiveLearn.Payment.Infrastructure.Jobs;
using LiveLearn.Payment.Infrastructure.Messaging;
using LiveLearn.Payment.Infrastructure.Messaging.Consumers;
using LiveLearn.Payment.Infrastructure.Repositories;
using LiveLearn.Payment.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Quartz;
using Stripe;

namespace LiveLearn.Payment.Infrastructure;


public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddPaymentInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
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
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter("payment", false));

            x.AddConsumer<CreateCheckoutSessionConsumer, CreateCheckoutSessionConsumerDefinition>();
            x.AddConsumer<RequestPaymentConsumer, RequestPaymentConsumerDefinition>();
            x.AddConsumer<OrderLineEnrolledConsumer, OrderLineEnrolledConsumerDefinition>();
            x.AddConsumer<RefundOrderLineConsumer, RefundOrderLineConsumerDefinition>();
            x.AddConsumer<IssueLineRefundConsumer, IssueLineRefundConsumerDefinition>();
            x.AddConsumer<ExecuteTransferConsumer, ExecuteTransferConsumerDefinition>();
            x.AddConsumer<PayPlatformCommissionConsumer, PayPlatformCommissionConsumerDefinition>();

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

        var connectionString = configuration.GetConnectionString("PaymentDb")
            ?? throw new InvalidOperationException("Connection string 'PaymentDb' is not configured.");

        services.AddDbContext<WriteDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddDbContext<ReadDbContext>(options =>
            options.UseNpgsql(connectionString).UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        // Recurring jobs run as plain Quartz jobs (C2). The tables come from WriteDbContext's
        // migrations, so Quartz only validates the schema and never creates it.
        services.AddQuartz(q =>
        {
            q.SchedulerName = "payment-scheduler";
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
                // Several Payment instances share the store; clustering fires each trigger once.
                s.UseClustering();
            });

            q.AddJob<ReleaseMaturedEarningsJob>(j => j.WithIdentity(ReleaseMaturedEarningsJob.Key));
            q.AddTrigger(t => t
                .ForJob(ReleaseMaturedEarningsJob.Key)
                .WithIdentity("release-matured-earnings-daily")
                // Daily at 00:30 UTC (D14).
                .WithCronSchedule("0 30 0 * * ?", c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireHandlingInstructionFireAndProceed()));

            q.AddJob<StartPayoutRunJob>(j => j.WithIdentity(StartPayoutRunJob.Key));
            q.AddTrigger(t => t
                .ForJob(StartPayoutRunJob.Key)
                .WithIdentity("start-payout-run-daily")
                // Daily at 03:00 UTC, after the release; pays on the 1st, later days retry a failed run (D11).
                .WithCronSchedule("0 0 3 * * ?", c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireHandlingInstructionFireAndProceed()));

            q.AddJob<ReconcileBalanceJob>(j => j.WithIdentity(ReconcileBalanceJob.Key));
            q.AddTrigger(t => t
                .ForJob(ReconcileBalanceJob.Key)
                .WithIdentity("reconcile-balance-daily")
                // Daily at 04:00 UTC, after the release and the monthly payout run (D8, D14).
                .WithCronSchedule("0 0 4 * * ?", c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireHandlingInstructionFireAndProceed()));
        });
        services.AddQuartzHostedService(o => o.WaitForJobsToComplete = true);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOrderPaymentRepository, OrderPaymentRepository>();
        services.AddScoped<IEarningRepository, EarningRepository>();
        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<IPayoutAccountRepository, PayoutAccountRepository>();
        services.AddScoped<IPayoutRunRepository, PayoutRunRepository>();

        // Both sections are optional — the options carry the D5 / D6 defaults.
        services.AddOptions<RevenueShareOptions>()
            .Bind(configuration.GetSection(RevenueShareOptions.SectionName))
            .Validate(o => o.TutorShareRate is > 0 and < 1, "RevenueShare:TutorShareRate must be between 0 and 1")
            .ValidateOnStart();
        services.AddOptions<RefundOptions>()
            .Bind(configuration.GetSection(RefundOptions.SectionName))
            .Validate(o => o.WindowDays > 0, "Refund:WindowDays must be positive")
            .ValidateOnStart();

        services.AddOptions<StripeOptions>()
            .Bind(configuration.GetSection(StripeOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.SecretKey), "Stripe:SecretKey is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.PlatformWebhookSecret), "Stripe:PlatformWebhookSecret is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectWebhookSecret), "Stripe:ConnectWebhookSecret is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ThinWebhookSecret), "Stripe:ThinWebhookSecret is required")
            .Validate(o => Uri.IsWellFormedUriString(o.CheckoutSuccessUrl, UriKind.Absolute), "Stripe:CheckoutSuccessUrl must be an absolute URL")
            .Validate(o => Uri.IsWellFormedUriString(o.CheckoutCancelUrl, UriKind.Absolute), "Stripe:CheckoutCancelUrl must be an absolute URL")
            .Validate(o => IsHttpsUrl(o.PayoutOnboardingReturnUrl), "Stripe:PayoutOnboardingReturnUrl must be an absolute HTTPS URL")
            .Validate(o => IsHttpsUrl(o.PayoutOnboardingRefreshUrl), "Stripe:PayoutOnboardingRefreshUrl must be an absolute HTTPS URL")
            .ValidateOnStart();
        // StripeClient is thread-safe and reuses its HTTP connections, so one instance serves the app (D9).
        services.AddSingleton(sp => new StripeClient(sp.GetRequiredService<IOptions<StripeOptions>>().Value.SecretKey));
        services.AddScoped<ICheckoutGateway, StripeCheckoutGateway>();
        services.AddScoped<IRefundGateway, StripeRefundGateway>();
        services.AddScoped<IPayeeOnboardingGateway, StripePayeeOnboardingGateway>();
        services.AddScoped<ITransferGateway, StripeTransferGateway>();
        services.AddScoped<IPlatformBalanceGateway, StripePlatformBalanceGateway>();
        services.AddScoped<ILedgerReader, LedgerReader>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjectionExtensions).Assembly));

        // RabbitMQ is covered by MassTransit's own bus health check, registered by AddMassTransit.
        services.AddHealthChecks()
            .AddNpgSql(connectionString);

        return services;
    }

    // Stripe rejects non-HTTPS onboarding redirect URLs (D3).
    private static bool IsHttpsUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
