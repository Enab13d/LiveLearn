using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


// Tells other services (notifications) that a course went live.
internal sealed class LiveStreamStartedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<LiveStreamStartedDomainEvent>
{
    public async Task Handle(LiveStreamStartedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new LiveStreamStartedEvent(
            notification.SessionId,
            notification.CourseId,
            notification.HostId,
            notification.Title,
            notification.StartedAt), ct);
    }
}
