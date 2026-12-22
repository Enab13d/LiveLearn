using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Messages;
using LiveLearn.Notification.Domain.DomainEvents;

namespace LiveLearn.Notification.Application.DomainEventHandlers;


// Fans the notification out to every instance, each pushing it to the recipient's connections it holds. Staged in
// the outbox with the notification's insert, so the push goes out only once the notification is stored.
internal sealed class UserNotificationCreatedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<UserNotificationCreatedDomainEvent>
{
    public Task Handle(UserNotificationCreatedDomainEvent e, CancellationToken ct) =>
        eventBus.PublishAsync(new UserNotificationCreated(
            e.NotificationId, e.Audience, e.RecipientId, e.Type, e.Title, e.Body, e.ActionUrl, e.CreatedAt), ct);
}
