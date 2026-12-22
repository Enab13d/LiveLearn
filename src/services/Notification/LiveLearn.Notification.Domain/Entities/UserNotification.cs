using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Domain.DomainEvents;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Domain.Entities;


// A message for one user or for all admins, created from an integration event. SourceId is the business key of
// that event (EnrollmentId, SessionId, OrderId, ...): the repository's unique index on
// (Audience, RecipientId, Type, SourceId) keeps a redelivered event from creating a second notification.
public sealed class UserNotification : AggregateRoot<Guid>
{
    public NotificationAudience Audience { get; private set; }

    // Null for Admins.
    public Guid? RecipientId { get; private set; }

    public NotificationType Type { get; private set; }

    public Guid SourceId { get; private set; }

    public string Title { get; private set; } = null!;

    public string Body { get; private set; } = null!;

    // SPA route the notification opens, e.g. /live/{courseId}; null when there is none (no admin pages yet).
    public string? ActionUrl { get; private set; }

    public bool IsRead { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    // Null while unread.
    public DateTimeOffset? ReadAt { get; private set; }

    private UserNotification() { }

    public static UserNotification Create(
        Guid recipientId, NotificationType type, Guid sourceId, string title, string body, string actionUrl, DateTimeOffset createdAt)
        => New(NotificationAudience.User, recipientId, type, sourceId, title, body, actionUrl, createdAt);

    public static UserNotification CreateForAdmins(
        NotificationType type, Guid sourceId, string title, string body, DateTimeOffset createdAt)
        => New(NotificationAudience.Admins, null, type, sourceId, title, body, null, createdAt);

    // Marking a read notification again keeps the first ReadAt.
    public void MarkRead(DateTimeOffset readAt)
    {
        if (IsRead) return;

        IsRead = true;
        ReadAt = readAt;
    }

    private static UserNotification New(
        NotificationAudience audience, Guid? recipientId, NotificationType type, Guid sourceId,
        string title, string body, string? actionUrl, DateTimeOffset createdAt)
    {
        var notification = new UserNotification
        {
            Id = Guid.NewGuid(),
            Audience = audience,
            RecipientId = recipientId,
            Type = type,
            SourceId = sourceId,
            Title = title,
            Body = body,
            ActionUrl = actionUrl,
            CreatedAt = createdAt
        };

        // Its handler pushes the notification to the recipient's open connections.
        notification.RaiseDomainEvent(new UserNotificationCreatedDomainEvent(
            notification.Id, audience, recipientId, type, title, body, actionUrl, createdAt));

        return notification;
    }
}
