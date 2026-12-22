namespace LiveLearn.Streaming.Infrastructure.Configuration;


// MediaMTX's public addresses; it serves a session on the path live/{sessionId}.
internal sealed class LiveStreamOptions
{
    public static string SectionName => "LiveStream";

    // The RTMP server OBS publishes to, e.g. rtmp://localhost:1935/live. No trailing slash.
    public string RtmpServerUrl { get; set; } = string.Empty;

    // Where the browser reaches MediaMTX's HLS through the gateway, e.g. http://localhost/streaming/live, so the
    // playlist of a session is {HlsBaseUrl}/{sessionId}/index.m3u8. No trailing slash.
    public string HlsBaseUrl { get; set; } = string.Empty;
}
