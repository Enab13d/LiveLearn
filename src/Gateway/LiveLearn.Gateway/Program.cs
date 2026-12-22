using System.Reflection;
using System.Threading.RateLimiting;
using LiveLearn.Gateway.Infrastructure.Authentication;
using LiveLearn.Gateway.Infrastructure.Cors;
using LiveLearn.Gateway.Infrastructure.Health;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.OpenTelemetry()
    .CreateBootstrapLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);

    var serviceName = builder.Environment.ApplicationName;
    var serviceVersion = typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

    var serviceInstanceId = Environment.MachineName;

    builder.Host.UseSerilog((context, services, config) =>
    {
        config
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Service", builder.Environment.ApplicationName)
            .WriteTo.OpenTelemetry(options =>
            {
                options.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = serviceName,
                    ["service.version"] = serviceVersion,
                    ["service.instance.id"] = serviceInstanceId
                };
            });

        if (context.HostingEnvironment.IsDevelopment())
        {
            config.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {SourceContext}: {Message:lj}{NewLine}{Exception}");

        }
        else
        {
            config.WriteTo.Console(new CompactJsonFormatter());

        }
    });


    builder.Services.AddOpenTelemetry()
        .WithTracing(tracing => tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("Yarp.ReverseProxy"))
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter("System.Runtime"))
        .ConfigureResource(cfg =>
        {
            cfg.AddService(serviceName, serviceVersion: serviceVersion, serviceInstanceId: serviceInstanceId);
        })
        .UseOtlpExporter();


    builder.Services.AddOpenApi();
    builder.Services.AddHttpClient();
    builder.Services.AddReverseProxy()
        .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

    builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(nameof(JwtOptions)));
    builder.Services.Configure<HealthOptions>(builder.Configuration.GetSection(nameof(HealthOptions)));
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // trust nginx whatever Docker network address it gets; the gateway publishes no ports, so nginx is the only way in
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: partition => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 6,
                        QueueLimit = 0,
                    }
        )
        );

    });
    var corsPolicyOptions = builder.Configuration.GetSection(nameof(CorsPolicyOptions)).Get<CorsPolicyOptions>()
        ?? new CorsPolicyOptions();
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
        .WithOrigins(corsPolicyOptions.AllowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

    var jwtOptions = builder.Configuration.GetRequiredSection(nameof(JwtOptions)).Get<JwtOptions>()
           ?? throw new InvalidOperationException("JWT options not defined");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {


            options.Authority = jwtOptions.Authority;
            options.MetadataAddress = jwtOptions.MetadataAddress ?? throw new InvalidOperationException("Metadata address not specified");
            options.MapInboundClaims = false;
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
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

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("onlyAuthenticated", policy => policy.RequireAuthenticatedUser());


    builder.Services.AddHealthChecks()
        .AddCheck<AuthorizationServerHealthCheck>("keycloak", HealthStatus.Unhealthy);

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.AddDocument("catalog", "Catalog", "/catalog/openapi/v1.json");
            options.AddDocument("identity", "Identity", "/identity/openapi/v1.json");
            options.AddDocument("assessment", "Assessment", "/assessment/openapi/v1.json");
            options.AddDocument("enrollment", "Enrollment", "/enrollment/openapi/v1.json");
            options.AddDocument("ordering", "Ordering", "/ordering/openapi/v1.json");
            options.AddDocument("payment", "Payment", "/payment/openapi/v1.json");
            options.AddDocument("streaming", "Streaming", "/streaming/openapi/v1.json");
            options.AddDocument("notification", "Notification", "/notification/openapi/v1.json");
            options.AddDocument("certificate", "Certificate", "/certificate/openapi/v1.json");
            options
            .AddPreferredSecuritySchemes("OAuth2")
            .AddAuthorizationCodeFlow("OAuth2", flow =>
            {
                flow.ClientId = jwtOptions.ValidAudience;
                flow.Pkce = Pkce.Sha256;
                flow.SelectedScopes = ["openid"];
                flow.AuthorizationUrl = jwtOptions.AuthorizationUrl;
                flow.TokenUrl = jwtOptions.TokenUrl;
            });

        });
    }
    app.UseForwardedHeaders();
    app.UseHttpsRedirection();
    app.UseCors();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapReverseProxy();
    app.UseSerilogRequestLogging();
    app.MapHealthChecks("/health").AllowAnonymous();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
