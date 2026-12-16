namespace LiveLearn.Streaming.Infrastructure.Configuration;


// Catalog signs the tickets with the matching private key; Streaming only ever holds the public one.
internal sealed class WatchTicketOptions
{
    public static string SectionName => "WatchTicket";

    // Base64-encoded SubjectPublicKeyInfo ECDSA P-256 public key.
    public string PublicKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "livelearn-catalog";

    public string Audience { get; set; } = "livelearn-streaming";

    // Progress tickets, which only let the course owner follow a video's transcoding.
    public string ProgressAudience { get; set; } = "livelearn-streaming-progress";
}
