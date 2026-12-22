using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Messages;

// Notification-internal: a stored notification to push to its recipient's connections on every instance.
// RecipientId is null for the Admins audience.
public sealed record UserNotificationCreated(
    Guid NotificationId,
    NotificationAudience Audience,
    Guid? RecipientId,
    NotificationType Type,
    string Title,
    string Body,
    string? ActionUrl,
    DateTimeOffset CreatedAt);
