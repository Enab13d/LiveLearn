using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Certificate.Infrastructure.Services;


internal sealed class CertificateDetailsLookup(WriteDbContext dbContext) : ICertificateDetailsLookup
{
    public async Task<CertificateDetails?> GetAsync(Guid studentId, Guid courseId, CancellationToken ct = default)
    {
        var user = await dbContext.UserProjections.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == studentId, ct);
        var course = await dbContext.CourseProjections.AsNoTracking().FirstOrDefaultAsync(c => c.CourseId == courseId, ct);

        return user is null || course is null
            ? null
            : new CertificateDetails($"{user.FirstName} {user.LastName}", course.Title);
    }
}
