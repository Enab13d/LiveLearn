namespace LiveLearn.Notification.Domain.Enums;

public enum NotificationAudience
{
    // One recipient, RecipientId.
    User,

    // Every admin: stored once, listed for each of them, read state shared.
    Admins
}
