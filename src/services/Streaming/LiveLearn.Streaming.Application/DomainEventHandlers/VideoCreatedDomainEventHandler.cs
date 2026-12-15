using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Messages;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


// Stages the transcoding trigger in the outbox; it is delivered only once the video is saved.
internal sealed class VideoCreatedDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<VideoCreatedDomainEvent>
{
    public async Task Handle(VideoCreatedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new TranscodeVideo(notification.VideoId), ct);
    }
}
