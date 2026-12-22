using LiveLearn.Notification.Application.Dto;

namespace LiveLearn.Notification.Application.Services;


// Pushes a new notification to the matching connections on this instance.
public interface INotificationPush
{
    Task ToUserAsync(Guid userId, UserNotificationDto notification, CancellationToken ct);

    Task ToAdminsAsync(UserNotificationDto notification, CancellationToken ct);
}
