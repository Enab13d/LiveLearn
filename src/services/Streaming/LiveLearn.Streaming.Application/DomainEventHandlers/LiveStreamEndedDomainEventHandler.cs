using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


internal sealed class LiveStreamEndedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<LiveStreamEndedDomainEvent>
{
    public async Task Handle(LiveStreamEndedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new LiveStreamEndedEvent(
            notification.SessionId,
            notification.CourseId,
            notification.EndedAt), ct);
    }
}
