using Amazon.S3;
using Amazon.S3.Model;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LiveLearn.Certificate.Infrastructure.Services;


internal sealed class S3CertificateStorage(
    IAmazonS3 s3Client,
    [FromKeyedServices(S3CertificateStorage.PublicClientKey)] IAmazonS3 publicS3Client,
    TimeProvider timeProvider,
    IOptions<StorageOptions> options) : ICertificateStorage
{
    public const string PublicClientKey = "minio-public";

    private static readonly TimeSpan DownloadUrlTtl = TimeSpan.FromHours(1);

    public async Task UploadAsync(string storageKey, byte[] pdf, CancellationToken ct = default)
    {
        using var stream = new MemoryStream(pdf);
        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Value.CertificatesBucket,
            Key = storageKey,
            InputStream = stream,
            ContentType = "application/pdf",
        }, ct);
    }

    // Presigning is computed locally, no request is sent.
    public Task<string> GetDownloadUrlAsync(string storageKey, CancellationToken ct = default) =>
        publicS3Client.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = options.Value.CertificatesBucket,
            Key = storageKey,
            Verb = HttpVerb.GET,
            Expires = timeProvider.GetUtcNow().Add(DownloadUrlTtl).UtcDateTime,
            // The SDK defaults to HTTPS regardless of ServiceURL; local MinIO is plain HTTP.
            Protocol = new Uri(options.Value.PublicServiceUrl).Scheme == Uri.UriSchemeHttps ? Protocol.HTTPS : Protocol.HTTP,
            // Save the file instead of opening it in the tab.
            ResponseHeaderOverrides = { ContentDisposition = "attachment; filename=\"certificate.pdf\"" },
        });
}
