using LiveLearn.Certificate.Application.Repositories;
using LiveLearn.Certificate.Domain.Entities;
using LiveLearn.Certificate.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Certificate.Infrastructure.Repositories;


internal sealed class CertificateRepository(WriteDbContext dbContext) : ICertificateRepository
{
    public Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken ct = default) =>
        dbContext.Certificates.AnyAsync(c => c.StudentId == studentId && c.CourseId == courseId, ct);

    public void Add(CourseCertificate certificate) => dbContext.Certificates.Add(certificate);
}
