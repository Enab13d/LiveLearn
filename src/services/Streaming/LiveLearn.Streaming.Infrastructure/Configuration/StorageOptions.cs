namespace LiveLearn.Streaming.Infrastructure.Configuration;


internal sealed class StorageOptions
{
    public static string SectionName => "Storage";

    // Endpoint the service itself transfers files through (http://minio:9000 inside compose).
    public string ServiceUrl { get; set; } = string.Empty;

    // Endpoint the browser reaches; presigned URLs are signed for this host, so it can't be rewritten afterwards.
    public string PublicServiceUrl { get; set; } = string.Empty;

    public string RawVideosBucket { get; set; } = string.Empty;

    public string HlsBucket { get; set; } = string.Empty;
}
