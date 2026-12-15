using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


// Tells Catalog the upload cannot be played, so the owner can upload it again.
internal sealed class VideoTranscodingFailedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<VideoTranscodingFailedDomainEvent>
{
    public async Task Handle(VideoTranscodingFailedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new VideoTranscodingFailedEvent(
            notification.VideoId,
            notification.LectureId,
            notification.CourseId,
            notification.FailedAt), ct);
    }
}
