using LiveLearn.Notification.Application.Dto;
using LiveLearn.Notification.Application.Messages;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Enums;
using MassTransit;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Runs on every instance (see DependencyInjectionExtensions), each pushing to the connections it holds. No
// command: a push changes no state and has no business rule.
internal sealed class UserNotificationCreatedPushConsumer(INotificationPush push) : IConsumer<UserNotificationCreated>
{
    public Task Consume(ConsumeContext<UserNotificationCreated> context)
    {
        var m = context.Message;
        var dto = new UserNotificationDto(m.NotificationId, m.Type, m.Title, m.Body, m.ActionUrl, IsRead: false, m.CreatedAt);

        return m.Audience == NotificationAudience.Admins
            ? push.ToAdminsAsync(dto, context.CancellationToken)
            : push.ToUserAsync(m.RecipientId!.Value, dto, context.CancellationToken);
    }
}
