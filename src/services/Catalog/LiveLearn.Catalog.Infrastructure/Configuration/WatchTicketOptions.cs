namespace LiveLearn.Catalog.Infrastructure.Configuration;


// Catalog's video tickets: watch tickets (playback) and progress tickets (transcoding progress), both
// signed with PrivateKey. Streaming validates them with the matching public key; it never sees PrivateKey.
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
}
