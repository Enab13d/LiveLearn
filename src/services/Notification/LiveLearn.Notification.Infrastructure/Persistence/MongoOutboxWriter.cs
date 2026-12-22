using LiveLearn.BuildingBlocks;
using MassTransit.MongoDbIntegration;
using MediatR;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Persistence;


// Writes run in the consuming message's MassTransit outbox transaction: the document and the messages published by
// domain-event handlers commit together. Events are dispatched before the write, like UnitOfWork.CommitAsync in the
// EF services: a publish staged by a handler is only stored with that transaction. Notifications are only created
// by consumers, so there's no bus outbox (UseBusOutbox); outside a consumer a publish would go straight to the
// broker, before the write, hence the guard.
internal sealed class MongoOutboxWriter(MongoDbContext mongoDbContext, IPublisher publisher)
{
    public async Task WriteAsync(AggregateRoot<Guid> aggregate, Func<IClientSessionHandle, Task> write, CancellationToken ct)
    {
        if (mongoDbContext.Session is not { IsInTransaction: true })
            throw new InvalidOperationException("Notifications are written only inside a consumer's outbox transaction.");

        var domainEvents = aggregate.DomainEvents.ToList();
        aggregate.ClearDomainEvents();

        foreach (var domainEvent in domainEvents)
            await publisher.Publish(domainEvent, ct);

        await write(mongoDbContext.Session);
    }
}
