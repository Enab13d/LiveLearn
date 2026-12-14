namespace LiveLearn.Gateway.Infrastructure.Cors;

// Browser origins allowed to call the gateway cross-origin; none in production, where nginx
// serves the SPA and the gateway from one origin.
internal sealed class CorsPolicyOptions
{
    public string[] AllowedOrigins { get; set; } = [];
}
