using System.Reflection;
using System.Text.Json.Serialization;
using HealthChecks.UI.Client;
using LiveLearn.Streaming.API.ExceptionHandlers;
using LiveLearn.Streaming.API.Hubs;
using LiveLearn.Streaming.API.Services;
using LiveLearn.Streaming.Application;
using LiveLearn.Streaming.Application.Commands;
using LiveLearn.Streaming.Application.Queries;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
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
            // LoggingBehavior logs every request's properties; the watch ticket is a credential.
            .Destructure.ByTransforming<GetStreamUrlQuery>(q => new { q.VideoId, WatchTicket = "***" })
            .Destructure.ByTransforming<GetPlaylistQuery>(q => new { q.VideoId, q.Rendition, WatchTicket = "***" })
            .Destructure.ByTransforming<JoinVideoProgressCommand>(c => new { c.VideoId, c.UserId, Ticket = "***" })
            // Live tickets and the stream key are credentials too; chat content is user content, so only its length.
            .Destructure.ByTransforming<StartLiveSessionCommand>(c => new { HostTicket = "***", c.Title })
            .Destructure.ByTransforming<GetActiveLiveSessionQuery>(q => new { q.CourseId, WatchTicket = "***" })
            .Destructure.ByTransforming<AuthorizeLiveMediaCommand>(c => new { c.Action, c.Protocol, c.Path, Token = "***" })
            .Destructure.ByTransforming<JoinLiveSessionCommand>(c => new { c.SessionId, c.UserId, WatchTicket = "***" })
            .Destructure.ByTransforming<PostChatMessageCommand>(c => new { c.SessionId, c.SenderId, ContentLength = c.Content?.Length })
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
            .AddSource("MassTransit"))
        .WithMetrics(metrics => metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter("System.Runtime"))
        .ConfigureResource(cfg =>
        {
            cfg.AddService(serviceName, serviceVersion: serviceVersion, serviceInstanceId: serviceInstanceId);
        })
        .UseOtlpExporter();

    var jwtOptions = builder.Configuration.GetRequiredSection(nameof(JwtOptions)).Get<JwtOptions>()
       ?? throw new InvalidOperationException("JWT options not defined");

    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, context, ct) =>
        {
            document.Servers = [new OpenApiServer { Url = "/streaming" }];
            var scheme = new OpenApiSecurityScheme()
            {
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri(jwtOptions.AuthorizationUrl!),
                        TokenUrl = new Uri(jwtOptions.TokenUrl!),
                        Scopes = new Dictionary<string, string>
                        {
                             { "openid", "OpenID Connect" }
                        }
                    }
                }
            };
            document.Components ??= new OpenApiComponents();
            var securitySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                ["OAuth2"] = scheme
            };
            document.Components.SecuritySchemes = securitySchemes;
            return Task.CompletedTask;
        });
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.Configure<RouteOptions>(options =>
    {
        options.LowercaseUrls = true;
    });
    builder.Services.AddControllers()
        .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, CurrentUser>();
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<IVideoProgressNotifier, SignalRVideoProgressNotifier>();
    builder.Services.AddSingleton<ILiveSessionNotifier, SignalRLiveSessionNotifier>();
    builder.Services.AddSingleton<LiveViewerRegistry>();
    builder.Services.AddHostedService<LiveViewerCountBroadcaster>();
    builder.Services.AddStreamingApplication();
    builder.Services.AddStreamingInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());


    var app = builder.Build();
    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseSerilogRequestLogging();
    app.MapControllers();
    // Under /hubs the JWT bearer handler also takes access_token from the query string (see AddStreamingInfrastructure).
    app.MapHub<VideoProgressHub>("/hubs/video-progress");
    app.MapHub<LiveSessionHub>("/hubs/live-sessions");
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    });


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
