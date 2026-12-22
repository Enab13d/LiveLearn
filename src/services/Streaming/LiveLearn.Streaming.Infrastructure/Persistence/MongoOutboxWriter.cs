using LiveLearn.BuildingBlocks;
using MassTransit.MongoDbIntegration;
using MediatR;
using MongoDB.Driver;

namespace LiveLearn.Streaming.Infrastructure.Persistence;


// Writes run in a MassTransit outbox transaction: the consumer's when called from one, otherwise one this writer
// begins and commits. The document and the messages published by domain-event handlers commit together. Events
// are dispatched before the write, like UnitOfWork.CommitAsync in the EF services: a publish staged by a handler
// is only stored with that transaction.
internal sealed class MongoOutboxWriter(MongoDbContext mongoDbContext, IPublisher publisher)
{
    public async Task WriteAsync(AggregateRoot<Guid> aggregate, Func<IClientSessionHandle, Task> write, CancellationToken ct)
    {
        // Outside a consumer nothing has begun a transaction. BeginTransaction is idempotent, so the bus outbox
        // reuses this one for the handlers' publishes.
        var ownsTransaction = mongoDbContext.Session is not { IsInTransaction: true };
        if (ownsTransaction) await mongoDbContext.BeginTransaction(ct);

        try
        {
            var domainEvents = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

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
