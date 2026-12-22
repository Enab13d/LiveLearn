using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;

namespace LiveLearn.Notification.Application.Repositories;


// MongoDB has no unit of work: every call writes immediately. "Visible" means addressed to the user, or to the
// Admins audience when the user is an admin; anything else reads as not found.
public interface IUserNotificationRepository
{
    // Whether this source event already produced the notification (the unique business key).
    Task<bool> ExistsAsync(NotificationAudience audience, Guid? recipientId, NotificationType type, Guid sourceId, CancellationToken ct = default);

    // Consumers only: inserts and stages the pushes raised by the aggregate in the consumer's outbox transaction. A concurrent duplicate
    // fails on the unique index and aborts it; the consumer's retry then finds the notification.
    Task AddAsync(UserNotification notification, CancellationToken ct = default);

    Task<UserNotification?> GetVisibleAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);

    // Writes IsRead and ReadAt only.
    Task UpdateReadStateAsync(UserNotification notification, CancellationToken ct = default);

    // One update for every unread visible notification; already-read ones keep their ReadAt, as MarkRead does.
    Task MarkAllReadAsync(Guid userId, bool isAdmin, DateTimeOffset readAt, CancellationToken ct = default);
}
