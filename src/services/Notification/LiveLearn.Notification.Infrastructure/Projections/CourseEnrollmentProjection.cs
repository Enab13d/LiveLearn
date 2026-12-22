using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Projections;


// Version-guarded upsert keyed by (CourseId, StudentId); a duplicate, late or out-of-order event changes nothing.
// Not written in the consumer's outbox transaction: a duplicate-key error would abort it, and the write is
// idempotent on its own.
internal sealed class CourseEnrollmentProjection(IMongoCollection<CourseEnrollment> collection)
{
    private static FilterDefinitionBuilder<CourseEnrollment> Filter => Builders<CourseEnrollment>.Filter;

    public async Task ApplyAsync(Guid courseId, Guid studentId, CourseEnrollmentStatus status, long version, CancellationToken ct)
    {
        if (await TryUpdateAsync(courseId, studentId, status, version, ct)) return;

        try
        {
            await collection.InsertOneAsync(new CourseEnrollment
            {
                CourseId = courseId,
                StudentId = studentId,
                Status = status,
                Version = version
            }, cancellationToken: ct);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            // Inserted concurrently: apply the version check against that row.
            await TryUpdateAsync(courseId, studentId, status, version, ct);
        }
    }

    // False when there's no row yet; true when it was updated or is already as new or newer.
    private async Task<bool> TryUpdateAsync(Guid courseId, Guid studentId, CourseEnrollmentStatus status, long version, CancellationToken ct)
    {
        var key = Filter.Eq(e => e.CourseId, courseId) & Filter.Eq(e => e.StudentId, studentId);
        var update = Builders<CourseEnrollment>.Update
            .Set(e => e.Status, status)
            .Set(e => e.Version, version);

        var result = await collection.UpdateOneAsync(key & Filter.Lt(e => e.Version, version), update, cancellationToken: ct);
        if (result.MatchedCount > 0) return true;

        return await collection.Find(key).AnyAsync(ct);
    }

    public static void CreateIndexes(IMongoCollection<CourseEnrollment> collection)
    {
        // The business key; also serves the fan-out query by CourseId.
        collection.Indexes.CreateOne(new CreateIndexModel<CourseEnrollment>(
            Builders<CourseEnrollment>.IndexKeys.Ascending(e => e.CourseId).Ascending(e => e.StudentId),
            new CreateIndexOptions { Name = "ux_course_student", Unique = true }));
    }
}
