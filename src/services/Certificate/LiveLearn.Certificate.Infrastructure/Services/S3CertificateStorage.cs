using Amazon.S3;
using Amazon.S3.Model;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LiveLearn.Certificate.Infrastructure.Services;


internal sealed class S3CertificateStorage(IAmazonS3 s3Client, IOptions<StorageOptions> options) : ICertificateStorage
{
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
}
