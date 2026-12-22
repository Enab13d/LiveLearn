namespace LiveLearn.Catalog.Infrastructure.Configuration;


// Catalog's tickets for Streaming: video watch tickets (playback), progress tickets (transcoding progress)
// and live host / watch tickets (live sessions), all signed with PrivateKey. Streaming validates them with the matching public key; it never sees PrivateKey.
internal sealed class WatchTicketOptions
{
    public static string SectionName => "WatchTicket";

    // Base64-encoded PKCS#8 ECDSA P-256 private key.
    public string PrivateKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "livelearn-catalog";

    public string Audience { get; set; } = "livelearn-streaming";

    public int TtlMinutes { get; set; } = 3;

    // A different audience, so a progress ticket can't be used as a watch ticket or the other way round.
    public string ProgressAudience { get; set; } = "livelearn-streaming-progress";

    public int ProgressTtlMinutes { get; set; } = 5;

    // Live tickets get their own audiences too, so none of them stands in for a video ticket or for the other.
    public string LiveHostAudience { get; set; } = "livelearn-streaming-live-host";

    public int LiveHostTtlMinutes { get; set; } = 5;

    public string LiveWatchAudience { get; set; } = "livelearn-streaming-live-watch";

    // The SPA refreshes it while the viewer stays on the live page.
    public int LiveWatchTtlMinutes { get; set; } = 10;
}
