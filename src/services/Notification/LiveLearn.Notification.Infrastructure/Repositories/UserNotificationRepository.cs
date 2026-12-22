using LiveLearn.Notification.Application.Repositories;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;
using LiveLearn.Notification.Infrastructure.Persistence;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Repositories;


// Inserts go through MongoOutboxWriter, so a notification and its push commit together. Read-state updates raise
// nothing and go straight to the collection.
internal sealed class UserNotificationRepository(IMongoCollection<UserNotification> collection, MongoOutboxWriter writer)
    : IUserNotificationRepository
{
    private static FilterDefinitionBuilder<UserNotification> Filter => Builders<UserNotification>.Filter;

    public Task<bool> ExistsAsync(NotificationAudience audience, Guid? recipientId, NotificationType type, Guid sourceId, CancellationToken ct = default)
    {
        var filter = Filter.Eq(n => n.Audience, audience)
            & Filter.Eq(n => n.RecipientId, recipientId)
            & Filter.Eq(n => n.Type, type)
            & Filter.Eq(n => n.SourceId, sourceId);

        return collection.Find(filter).AnyAsync(ct);
    }

    public Task AddAsync(UserNotification notification, CancellationToken ct = default)
    {
        return writer.WriteAsync(notification, s => collection.InsertOneAsync(s, notification, cancellationToken: ct), ct);
    }

    public async Task<UserNotification?> GetVisibleAsync(Guid id, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var filter = Filter.Eq(n => n.Id, id) & UserNotificationFilters.VisibleTo(userId, isAdmin);

        return await collection.Find(filter).FirstOrDefaultAsync(ct);
    }

    public Task UpdateReadStateAsync(UserNotification notification, CancellationToken ct = default)
    {
        var update = Builders<UserNotification>.Update
            .Set(n => n.IsRead, notification.IsRead)
            .Set(n => n.ReadAt, notification.ReadAt);

        // Guarded on IsRead, so a concurrent mark-read or read-all keeps the first ReadAt.
        var filter = Filter.Eq(n => n.Id, notification.Id) & Filter.Eq(n => n.IsRead, false);

        return collection.UpdateOneAsync(filter, update, cancellationToken: ct);
    }

    public Task MarkAllReadAsync(Guid userId, bool isAdmin, DateTimeOffset readAt, CancellationToken ct = default)
    {
        var filter = UserNotificationFilters.VisibleTo(userId, isAdmin) & Filter.Eq(n => n.IsRead, false);
        var update = Builders<UserNotification>.Update
            .Set(n => n.IsRead, true)
            .Set(n => n.ReadAt, readAt);

        return collection.UpdateManyAsync(filter, update, cancellationToken: ct);
    }

    // Run once at startup; creating an index that already exists is a no-op.
    public static void CreateIndexes(IMongoCollection<UserNotification> collection)
    {
        var keys = Builders<UserNotification>.IndexKeys;

        // One notification per source event and recipient, so a redelivered event can't add a second one.
        // Not partial or sparse: Admins rows (RecipientId null) need the same protection.
        var onePerSource = new CreateIndexModel<UserNotification>(
            keys.Ascending(n => n.Audience).Ascending(n => n.RecipientId).Ascending(n => n.Type).Ascending(n => n.SourceId),
            new CreateIndexOptions { Name = "ux_audience_recipient_type_source", Unique = true });

        // The list query: a recipient's notifications in its sort order (Admins rows sit under RecipientId null).
        var byRecipient = new CreateIndexModel<UserNotification>(
            keys.Ascending(n => n.RecipientId).Descending(n => n.CreatedAt).Ascending(n => n.Id),
            new CreateIndexOptions { Name = "ix_recipient_created_id" });

        collection.Indexes.CreateMany([onePerSource, byRecipient]);
    }
}
