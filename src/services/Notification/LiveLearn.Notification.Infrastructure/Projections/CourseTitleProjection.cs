using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Projections;


// Time-guarded upsert keyed by CourseId; a duplicate, late or out-of-order event changes nothing. Not written in
// the consumer's outbox transaction: a duplicate-key error would abort it, and the write is idempotent on its own.
internal sealed class CourseTitleProjection(IMongoCollection<CourseTitle> collection)
{
    private static FilterDefinitionBuilder<CourseTitle> Filter => Builders<CourseTitle>.Filter;

    public async Task ApplyAsync(Guid courseId, string title, DateTimeOffset setAt, CancellationToken ct)
    {
        if (await TryUpdateAsync(courseId, title, setAt, ct)) return;

        try
        {
            await collection.InsertOneAsync(new CourseTitle { CourseId = courseId, Title = title, TitleSetAt = setAt }, cancellationToken: ct);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            // Inserted concurrently: apply the time check against that row.
            await TryUpdateAsync(courseId, title, setAt, ct);
        }
    }

    // False when there's no row yet; true when it was updated or is already as new or newer.
    private async Task<bool> TryUpdateAsync(Guid courseId, string title, DateTimeOffset setAt, CancellationToken ct)
    {
        var key = Filter.Eq(c => c.CourseId, courseId);
        var update = Builders<CourseTitle>.Update
            .Set(c => c.Title, title)
            .Set(c => c.TitleSetAt, setAt);

        var result = await collection.UpdateOneAsync(key & Filter.Lt(c => c.TitleSetAt, setAt), update, cancellationToken: ct);
        if (result.MatchedCount > 0) return true;

        return await collection.Find(key).AnyAsync(ct);
    }
}
