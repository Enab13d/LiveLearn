using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using LiveLearn.Identity.Application.Services;
using LiveLearn.Identity.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LiveLearn.Identity.Infrastructure.Services;

internal sealed class MinioAvatarStorage(
    IAmazonS3 s3Client,
    [FromKeyedServices(MinioAvatarStorage.PublicClientKey)] IAmazonS3 publicS3Client,
    TimeProvider timeProvider,
    IOptions<StorageOptions> options) : IAvatarStorage
{
    public const string PublicClientKey = "minio-public";

    public Task<string> GetUploadUrlAsync(string uploadKey, string contentType, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = options.Value.MediaBucket,
            Key = uploadKey,
            Verb = HttpVerb.PUT,
            // signed, so the upload must declare this type
            ContentType = contentType,
            Expires = timeProvider.GetUtcNow().AddMinutes(options.Value.UploadUrlTtlMinutes).UtcDateTime,
            // The SDK defaults to HTTPS regardless of ServiceURL; local MinIO is plain HTTP.
            Protocol = new Uri(options.Value.PublicServiceUrl).Scheme == Uri.UriSchemeHttps ? Protocol.HTTPS : Protocol.HTTP,
        };
        // Presigning is computed locally, no request is sent.
        return publicS3Client.GetPreSignedURLAsync(request);
    }

    public async Task<StoredObjectInfo?> GetUploadInfoAsync(string uploadKey, CancellationToken ct = default)
    {
        try
        {
            var metadata = await s3Client.GetObjectMetadataAsync(options.Value.MediaBucket, uploadKey, ct);
            return new StoredObjectInfo(metadata.ContentLength, metadata.Headers.ContentType);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    // The upload itself stays: the bucket's lifecycle rule expires the upload folder (minio init.sh).
    public Task PublishAsync(string uploadKey, string publicKey, CancellationToken ct = default) =>
        s3Client.CopyObjectAsync(options.Value.MediaBucket, uploadKey, options.Value.MediaBucket, publicKey, ct);

    public string GetPublicUrl(string publicKey) =>
        $"{options.Value.MediaPublicBaseUrl.TrimEnd('/')}/{publicKey}";
}
