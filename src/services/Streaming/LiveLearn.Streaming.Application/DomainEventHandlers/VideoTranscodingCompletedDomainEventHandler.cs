using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


// Tells Catalog the lecture video is playable.
internal sealed class VideoTranscodingCompletedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<VideoTranscodingCompletedDomainEvent>
{
    public async Task Handle(VideoTranscodingCompletedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new VideoTranscodingCompletedEvent(
            notification.VideoId,
            notification.LectureId,
            notification.CourseId,
            notification.Duration,
            notification.CompletedAt), ct);
    }
}
