using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using MassTransit.MongoDbIntegration;
using MediatR;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure.Repositories;


// Writes run in a MassTransit outbox transaction: the consumer's when called from one, otherwise one this
// repository begins and commits. The document and the messages published by domain-event handlers commit
// together. Events are dispatched before the write, like UnitOfWork.CommitAsync in the EF services: a publish
// staged by a handler is only stored with that transaction.
internal sealed class VideoRepository(IMongoCollection<Video> collection, MongoDbContext mongoDbContext, IPublisher publisher)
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
        return WriteAsync(video, session => collection.InsertOneAsync(session, video, cancellationToken: ct), ct);
    }

    public Task UpdateAsync(Video video, CancellationToken ct = default)
    {
        return WriteAsync(video, session => collection.ReplaceOneAsync(session, v => v.Id == video.Id, video, cancellationToken: ct), ct);
    }

    private async Task WriteAsync(Video video, Func<IClientSessionHandle, Task> write, CancellationToken ct)
    {
        // Outside a consumer nothing has begun a transaction. BeginTransaction is idempotent, so the bus outbox
        // reuses this one for the handlers' publishes.
        var ownsTransaction = mongoDbContext.Session is not { IsInTransaction: true };
        if (ownsTransaction) await mongoDbContext.BeginTransaction(ct);

        try
        {
            var domainEvents = video.DomainEvents.ToList();
            video.ClearDomainEvents();

            foreach (var domainEvent in domainEvents)
                await publisher.Publish(domainEvent, ct);

            await write(mongoDbContext.Session!);

            if (ownsTransaction) await mongoDbContext.CommitTransaction(ct);
        }
        catch
        {
            // A failed commit already ended the transaction; aborting then would hide the real error.
            if (ownsTransaction && mongoDbContext.Session is { IsInTransaction: true })
                await mongoDbContext.AbortTransaction(CancellationToken.None);
            throw;
        }
    }
}
