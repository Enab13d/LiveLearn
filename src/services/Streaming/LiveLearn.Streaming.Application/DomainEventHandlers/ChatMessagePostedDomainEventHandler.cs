using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Messages;
using LiveLearn.Streaming.Domain.DomainEvents;

namespace LiveLearn.Streaming.Application.DomainEventHandlers;


// Fans the message out to every instance, each pushing it to its own viewers of the session.
internal sealed class ChatMessagePostedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<ChatMessagePostedDomainEvent>
{
    public async Task Handle(ChatMessagePostedDomainEvent notification, CancellationToken ct)
    {
        var message = notification.Message;

        await eventBus.PublishAsync(new LiveChatMessagePosted(
            notification.SessionId, message.SenderId, message.SenderName, message.Content, message.SentAt), ct);
    }
}
