using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LiveLearn.Streaming.Infrastructure.Services;


internal sealed class MinioStorageService(
    IAmazonS3 s3Client,
    [FromKeyedServices(MinioStorageService.PublicClientKey)] IAmazonS3 publicS3Client,
    IOptions<StorageOptions> options) : IStorageService
{
    public const string PublicClientKey = "minio-public";

    public async Task<Stream> OpenRawVideoAsync(string objectKey, CancellationToken ct = default)
    {
        // Disposing the returned stream releases the response.
        var response = await s3Client.GetObjectAsync(options.Value.RawVideosBucket, objectKey, ct);
        return response.ResponseStream;
    }

    public async Task UploadHlsFileAsync(string objectKey, Stream content, string contentType, CancellationToken ct = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = options.Value.HlsBucket,
            Key = objectKey,
            InputStream = content,
            ContentType = contentType,
            // The caller owns the stream.
            AutoCloseStream = false,
        };
        await s3Client.PutObjectAsync(request, ct);
    }

    public async Task<string?> ReadHlsTextFileAsync(string objectKey, CancellationToken ct = default)
    {
        try
        {
            using var response = await s3Client.GetObjectAsync(options.Value.HlsBucket, objectKey, ct);
            using var reader = new StreamReader(response.ResponseStream);
            return await reader.ReadToEndAsync(ct);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public string GetHlsFileUrl(string objectKey, DateTimeOffset expiresAt)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = options.Value.HlsBucket,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = expiresAt.UtcDateTime,
            // The SDK defaults to HTTPS regardless of ServiceURL; local MinIO is plain HTTP.
            Protocol = new Uri(options.Value.PublicServiceUrl).Scheme == Uri.UriSchemeHttps ? Protocol.HTTPS : Protocol.HTTP,
        };
        // Presigning is computed locally, no request is sent.
        return publicS3Client.GetPreSignedURL(request);
    }
}
