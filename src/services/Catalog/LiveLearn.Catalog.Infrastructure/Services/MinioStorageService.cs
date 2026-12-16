using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LiveLearn.Catalog.Infrastructure.Services;


internal sealed class MinioStorageService(
    IAmazonS3 s3Client,
    [FromKeyedServices(MinioStorageService.PublicClientKey)] IAmazonS3 publicS3Client,
    TimeProvider timeProvider,
    IOptions<StorageOptions> options) : IStorageService
{
    public const string PublicClientKey = "minio-public";

    public Task<string> GetRawVideoUploadUrlAsync(string objectKey, CancellationToken ct = default) =>
        publicS3Client.GetPreSignedURLAsync(UploadRequest(options.Value.RawVideosBucket, objectKey));

    public Task<string> GetThumbnailUploadUrlAsync(string uploadKey, string contentType, CancellationToken ct = default)
    {
        var request = UploadRequest(options.Value.ThumbnailsBucket, uploadKey);
        // signed, so the upload must declare this type
        request.ContentType = contentType;
        // Presigning is computed locally, no request is sent.
        return publicS3Client.GetPreSignedURLAsync(request);
    }

    public async Task<StoredObjectInfo?> GetThumbnailUploadInfoAsync(string uploadKey, CancellationToken ct = default)
    {
        try
        {
            var metadata = await s3Client.GetObjectMetadataAsync(options.Value.ThumbnailsBucket, uploadKey, ct);
            return new StoredObjectInfo(metadata.ContentLength, metadata.Headers.ContentType);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    // The upload itself stays: the bucket's lifecycle rule expires the upload folder (minio init.sh).
    public Task PublishThumbnailAsync(string uploadKey, string publicKey, CancellationToken ct = default) =>
        s3Client.CopyObjectAsync(options.Value.ThumbnailsBucket, uploadKey, options.Value.ThumbnailsBucket, publicKey, ct);

    public string GetThumbnailPublicUrl(string publicKey) =>
        $"{options.Value.ThumbnailsPublicBaseUrl.TrimEnd('/')}/{publicKey}";

    private GetPreSignedUrlRequest UploadRequest(string bucket, string objectKey) => new()
    {
        BucketName = bucket,
        Key = objectKey,
        Verb = HttpVerb.PUT,
        Expires = timeProvider.GetUtcNow().AddMinutes(options.Value.UploadUrlTtlMinutes).UtcDateTime,
        // The SDK defaults to HTTPS regardless of ServiceURL; local MinIO is plain HTTP.
        Protocol = new Uri(options.Value.PublicServiceUrl).Scheme == Uri.UriSchemeHttps ? Protocol.HTTPS : Protocol.HTTP,
    };
}
