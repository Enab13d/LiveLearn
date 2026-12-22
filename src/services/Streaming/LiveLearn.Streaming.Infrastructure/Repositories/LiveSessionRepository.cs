using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Infrastructure.Persistence;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure.Repositories;


// Writes go through MongoOutboxWriter, so a session and the events it raised commit together. The collection's
// unique partial index on CourseId (Status Live) keeps a course to one live session.
internal sealed class LiveSessionRepository(IMongoCollection<LiveSession> collection, MongoOutboxWriter writer)
    : ILiveSessionRepository
{
    public async Task<LiveSession?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await collection.Find(s => s.Id == id).FirstOrDefaultAsync(ct);
    }

    public async Task<LiveSession?> GetLiveByCourseIdAsync(Guid courseId, CancellationToken ct = default)
    {
        return await collection.Find(s => s.CourseId == courseId && s.Status == LiveSessionStatus.Live).FirstOrDefaultAsync(ct);
    }

    public Task AddAsync(LiveSession session, CancellationToken ct = default)
    {
        return writer.WriteAsync(session, s => collection.InsertOneAsync(s, session, cancellationToken: ct), ct);
    }

    public Task UpdateAsync(LiveSession session, CancellationToken ct = default)
    {
        return writer.WriteAsync(session, s => collection.ReplaceOneAsync(s, x => x.Id == session.Id, session, cancellationToken: ct), ct);
    }

    // Run once at startup; creating an index that already exists is a no-op.
    public static void CreateIndexes(IMongoCollection<LiveSession> collection)
    {
        var oneLivePerCourse = new CreateIndexModel<LiveSession>(
            Builders<LiveSession>.IndexKeys.Ascending(s => s.CourseId),
            new CreateIndexOptions<LiveSession>
            {
                Name = "ux_course_live",
                Unique = true,
                PartialFilterExpression = Builders<LiveSession>.Filter.Eq(s => s.Status, LiveSessionStatus.Live)
            });

        collection.Indexes.CreateOne(oneLivePerCourse);
    }
}
