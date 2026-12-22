namespace LiveLearn.Identity.Infrastructure.Configuration;

internal sealed class StorageOptions
{
    public static string SectionName => "Storage";

    // Endpoint the service itself talks to (http://minio:9000 inside compose).
    public string ServiceUrl { get; set; } = string.Empty;

    // Endpoint the browser reaches; presigned URLs are signed for this host, so it can't be rewritten afterwards.
    public string PublicServiceUrl { get; set; } = string.Empty;

    // Holds both the private avatar uploads and the public-read avatars (minio init.sh).
    public string MediaBucket { get; set; } = string.Empty;

    public int UploadUrlTtlMinutes { get; set; } = 10;

    // Where browsers read the public-read avatars, e.g. http://localhost:9000/media
    public string MediaPublicBaseUrl { get; set; } = string.Empty;
}
