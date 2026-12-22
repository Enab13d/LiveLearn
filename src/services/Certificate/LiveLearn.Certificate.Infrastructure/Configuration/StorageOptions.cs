namespace LiveLearn.Certificate.Infrastructure.Configuration;


internal sealed class StorageOptions
{
    public static string SectionName => "Storage";

    // Endpoint the service itself talks to (http://minio:9000 inside compose).
    public string ServiceUrl { get; set; } = string.Empty;

    // Endpoint the browser reaches; presigned download URLs are signed for it (http://localhost:9000 in dev).
    public string PublicServiceUrl { get; set; } = string.Empty;

    public string CertificatesBucket { get; set; } = string.Empty;
}
