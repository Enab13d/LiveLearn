using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Persistence;


// The one definition of which notifications a caller may see; the repository and the list query both use it.
internal static class UserNotificationFilters
{
    private static FilterDefinitionBuilder<UserNotification> Filter => Builders<UserNotification>.Filter;

    public static FilterDefinition<UserNotification> VisibleTo(Guid userId, bool isAdmin)
    {
        var own = Filter.Eq(n => n.Audience, NotificationAudience.User) & Filter.Eq(n => n.RecipientId, userId);

        // RecipientId null is implied by Admins; stating it lets both branches use ix_recipient_created_id.
        var admins = Filter.Eq(n => n.Audience, NotificationAudience.Admins) & Filter.Eq(n => n.RecipientId, null);

        return isAdmin ? own | admins : own;
    }
}
