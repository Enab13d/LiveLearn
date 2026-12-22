using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Messages;
using LiveLearn.Streaming.Application.Services;
using MassTransit;

namespace LiveLearn.Streaming.Infrastructure.Messaging.Consumers;


// Runs on every instance (see DependencyInjectionExtensions), each pushing to the viewers connected to it. No
// command: a push changes no state and has no business rule.
internal sealed class LiveChatMessageNotificationConsumer(ILiveSessionNotifier notifier)
    : IConsumer<LiveChatMessagePosted>
{
    public Task Consume(ConsumeContext<LiveChatMessagePosted> context)
    {
        var m = context.Message;
        return notifier.MessageReceivedAsync(m.SessionId, new ChatMessageDto(m.SenderId, m.SenderName, m.Content, m.SentAt), context.CancellationToken);
    }
}
