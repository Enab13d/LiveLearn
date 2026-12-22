using LiveLearn.Certificate.Domain.Entities;

namespace LiveLearn.Certificate.Application.Repositories;


public interface ICertificateRepository
{
    Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken ct = default);

    void Add(CourseCertificate certificate);
}
