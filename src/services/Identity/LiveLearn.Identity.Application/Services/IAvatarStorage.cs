namespace LiveLearn.Identity.Application.Services;

public interface IAvatarStorage
{
    // Presigned PUT URL for a private avatar upload; the upload must send the same Content-Type.
    public Task<string> GetUploadUrlAsync(string uploadKey, string contentType, CancellationToken ct = default);

    // null when nothing was uploaded to the key.
    public Task<StoredObjectInfo?> GetUploadInfoAsync(string uploadKey, CancellationToken ct = default);

    // Copies a checked upload to its public-read key.
    public Task PublishAsync(string uploadKey, string publicKey, CancellationToken ct = default);

    // The permanent URL browsers read a published avatar from.
    public string GetPublicUrl(string publicKey);
}

public sealed record StoredObjectInfo(long SizeBytes, string ContentType);
