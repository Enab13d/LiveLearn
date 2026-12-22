using LiveLearn.Notification.Domain.Entities;

namespace LiveLearn.Notification.Application.Repositories;


// MongoDB has no unit of work: every call writes immediately. "Visible" means addressed to the user, or to the
// Admins audience when the user is an admin; anything else reads as not found.
public interface IUserNotificationRepository
{
    Task<UserNotification?> GetVisibleAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default);

    // Writes IsRead and ReadAt only.
    Task UpdateReadStateAsync(UserNotification notification, CancellationToken ct = default);

    // One update for every unread visible notification; already-read ones keep their ReadAt, as MarkRead does.
    Task MarkAllReadAsync(Guid userId, bool isAdmin, DateTimeOffset readAt, CancellationToken ct = default);
}
