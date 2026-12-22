using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.ValueObjects;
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

    public Task UpdateStatusAsync(LiveSession session, CancellationToken ct = default)
    {
        var update = Builders<LiveSession>.Update
            .Set(x => x.Status, session.Status)
            .Set(x => x.EndedAt, session.EndedAt);

        return writer.WriteAsync(session, s => collection.UpdateOneAsync(s, x => x.Id == session.Id, update, cancellationToken: ct), ct);
    }

    // The Live check happens on the loaded session, so a post racing End by milliseconds may still be stored and
    // pushed after SessionEnded; accepted, as it changes nothing but one late chat line.
    public Task AppendChatMessageAsync(LiveSession session, ChatMessage message, CancellationToken ct = default)
    {
        // Chat is mapped from a private field, so it's addressed by its element name.
        var update = Builders<LiveSession>.Update.PushEach(nameof(LiveSession.Chat), [message], slice: -LiveSession.ChatHistoryLimit);

        return writer.WriteAsync(session, s => collection.UpdateOneAsync(s, x => x.Id == session.Id, update, cancellationToken: ct), ct);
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
