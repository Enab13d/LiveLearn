namespace LiveLearn.Catalog.Application.Services;


public interface IStorageService
{
    // Presigned PUT URL for the raw-videos bucket; the client uploads directly to MinIO.
    public Task<string> GetRawVideoUploadUrlAsync(string objectKey, CancellationToken ct = default);

    // Presigned PUT URL for a private thumbnail upload; the upload must send the same Content-Type.
    public Task<string> GetThumbnailUploadUrlAsync(string uploadKey, string contentType, CancellationToken ct = default);

    // null when nothing was uploaded to the key.
    public Task<StoredObjectInfo?> GetThumbnailUploadInfoAsync(string uploadKey, CancellationToken ct = default);

    // Copies a checked upload to its public-read key.
    public Task PublishThumbnailAsync(string uploadKey, string publicKey, CancellationToken ct = default);

    // The permanent URL browsers read a published thumbnail from.
    public string GetThumbnailPublicUrl(string publicKey);
}

public sealed record StoredObjectInfo(long SizeBytes, string ContentType);
