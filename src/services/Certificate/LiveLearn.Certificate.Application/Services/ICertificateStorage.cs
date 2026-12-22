namespace LiveLearn.Certificate.Application.Services;


public interface ICertificateStorage
{
    // Overwrites an existing object with the same key.
    Task UploadAsync(string storageKey, byte[] pdf, CancellationToken ct = default);
}
