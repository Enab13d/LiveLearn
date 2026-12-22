using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Infrastructure.Projections;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Services;


internal sealed class CourseEnrolleeReader(IMongoCollection<CourseEnrollment> collection) : ICourseEnrolleeReader
{
    public async Task<IReadOnlyList<Guid>> GetActiveStudentIdsAsync(Guid courseId, CancellationToken ct) =>
        await collection.Find(e => e.CourseId == courseId && e.Status == CourseEnrollmentStatus.Active)
            .Project(e => e.StudentId)
            .ToListAsync(ct);
}
