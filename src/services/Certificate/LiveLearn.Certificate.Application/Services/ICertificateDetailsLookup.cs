namespace LiveLearn.Certificate.Application.Services;


public sealed record CertificateDetails(string StudentName, string CourseTitle);

// Reads the local user / course projections. Null while either hasn't arrived yet.
public interface ICertificateDetailsLookup
{
    Task<CertificateDetails?> GetAsync(Guid studentId, Guid courseId, CancellationToken ct = default);
}
