using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Application.Services;
using MassTransit;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// Runs on every instance (see DependencyInjectionExtensions), each pushing to the clients connected to it. No
// command: a push changes no state and has no business rule.
internal sealed class VideoReadyNotificationConsumer(IVideoProgressNotifier notifier)
    : IConsumer<VideoTranscodingCompletedEvent>
{
    public Task Consume(ConsumeContext<VideoTranscodingCompletedEvent> context) =>
        notifier.ReadyAsync(context.Message.VideoId, context.CancellationToken);
}
