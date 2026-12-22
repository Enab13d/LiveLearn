using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Infrastructure.Persistence;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure.Repositories;


// Writes go through MongoOutboxWriter, so a video and the events it raised commit together.
internal sealed class VideoRepository(IMongoCollection<Video> collection, MongoOutboxWriter writer)
    : IVideoRepository
{
    public async Task<Video?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await collection.Find(v => v.Id == id).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetProcessingIdsAsync(CancellationToken ct = default)
    {
        return await collection.Find(v => v.Status == VideoStatus.Processing).Project(v => v.Id).ToListAsync(ct);
    }

    public Task AddAsync(Video video, CancellationToken ct = default)
    {
        return writer.WriteAsync(video, session => collection.InsertOneAsync(session, video, cancellationToken: ct), ct);
    }

    public Task UpdateAsync(Video video, CancellationToken ct = default)
    {
        return writer.WriteAsync(video, session => collection.ReplaceOneAsync(session, v => v.Id == video.Id, video, cancellationToken: ct), ct);
    }
}
