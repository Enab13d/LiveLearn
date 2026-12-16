using LiveLearn.Streaming.Application.Messages;
using LiveLearn.Streaming.Application.Services;
using MassTransit;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// Runs on every instance (see DependencyInjectionExtensions), each pushing to the clients connected to it. No
// command: a push changes no state and has no business rule.
internal sealed class VideoProgressNotificationConsumer(IVideoProgressNotifier notifier)
    : IConsumer<VideoTranscodingProgressed>
{
    public Task Consume(ConsumeContext<VideoTranscodingProgressed> context) =>
        notifier.ProgressAsync(context.Message.VideoId, context.Message.Percent, context.CancellationToken);
}
