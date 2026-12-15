namespace LiveLearn.Catalog.Infrastructure.Configuration;


internal sealed class StorageOptions
{
    public static string SectionName => "Storage";

    public string ServiceUrl { get; set; } = string.Empty;

    public string RawVideosBucket { get; set; } = string.Empty;

    public int UploadUrlTtlMinutes { get; set; } = 10;

    public string ThumbnailsBucket { get; set; } = string.Empty;

    // Where browsers read the public-read thumbnails, e.g. http://localhost:9000/media
    public string ThumbnailsPublicBaseUrl { get; set; } = string.Empty;
}
