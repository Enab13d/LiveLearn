using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Infrastructure.Projections;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Services;


internal sealed class CourseTitleLookup(IMongoCollection<CourseTitle> collection) : ICourseTitleLookup
{
    public async Task<string?> GetTitleAsync(Guid courseId, CancellationToken ct) =>
        await collection.Find(c => c.CourseId == courseId).Project(c => c.Title).FirstOrDefaultAsync(ct);
}
