using LiveLearn.Contracts.Streaming;
using LiveLearn.Streaming.Application.Services;
using MassTransit;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// Runs on every instance (see DependencyInjectionExtensions), each pushing to the viewers connected to it. No
// command: a push changes no state and has no business rule.
internal sealed class LiveSessionEndedNotificationConsumer(ILiveSessionNotifier notifier)
    : IConsumer<LiveStreamEndedEvent>
{
    public Task Consume(ConsumeContext<LiveStreamEndedEvent> context) =>
        notifier.SessionEndedAsync(context.Message.SessionId, context.CancellationToken);
}
