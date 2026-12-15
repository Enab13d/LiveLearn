namespace LiveLearn.Streaming.Infrastructure.Configuration;


internal sealed class PlaybackOptions
{
    public static string SectionName => "Playback";

    // Where the browser reaches this service through the gateway, e.g. http://localhost/streaming in development
    // or /streaming when the SPA and the gateway share an origin. No trailing slash.
    public string PlaylistBaseUrl { get; set; } = string.Empty;
}
