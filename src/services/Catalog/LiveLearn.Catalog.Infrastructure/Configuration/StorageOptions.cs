namespace LiveLearn.Catalog.Infrastructure.Configuration;


internal sealed class StorageOptions
{
    public static string SectionName => "Storage";

    // Endpoint the service itself talks to (http://minio:9000 inside compose).
    public string ServiceUrl { get; set; } = string.Empty;

    // Endpoint the browser reaches; presigned URLs are signed for this host, so it can't be rewritten afterwards.
    public string PublicServiceUrl { get; set; } = string.Empty;

    public string RawVideosBucket { get; set; } = string.Empty;

    public int UploadUrlTtlMinutes { get; set; } = 10;

    public string ThumbnailsBucket { get; set; } = string.Empty;

    // Where browsers read the public-read thumbnails, e.g. http://localhost:9000/media
    public string ThumbnailsPublicBaseUrl { get; set; } = string.Empty;
}
