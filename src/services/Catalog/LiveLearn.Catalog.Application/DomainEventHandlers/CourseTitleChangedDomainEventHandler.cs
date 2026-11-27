using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Domain.DomainEvents;
using LiveLearn.Contracts.Catalog;

namespace LiveLearn.Catalog.Application.DomainEventHandlers;


internal sealed class CourseTitleChangedDomainEventHandler(IEventBus eventBus, TimeProvider timeProvider) : IDomainEventHandler<CourseTitleChangedDomainEvent>
{
    public async Task Handle(CourseTitleChangedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(
            new CourseTitleChangedEvent(notification.CourseId, notification.Title, timeProvider.GetUtcNow()), ct);
    }
}
