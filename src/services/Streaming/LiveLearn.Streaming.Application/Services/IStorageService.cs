namespace LiveLearn.Streaming.Application.Services;


// Raw keys are relative to the raw-videos bucket, HLS keys to the HLS bucket.
public interface IStorageService
{
    Task<Stream> OpenRawVideoAsync(string objectKey, CancellationToken ct = default);

    Task UploadHlsFileAsync(string objectKey, Stream content, string contentType, CancellationToken ct = default);

    // Null when the object does not exist.
    Task<string?> ReadHlsTextFileAsync(string objectKey, CancellationToken ct = default);

    string GetHlsFileUrl(string objectKey, DateTimeOffset expiresAt);
}
