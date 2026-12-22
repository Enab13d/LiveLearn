using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LiveLearn.Notification.Infrastructure.Persistence;


// Explicit maps: the aggregate has private setters, a private constructor and its Id on the base class.
// Serializers are set per member, so nothing global clashes with MassTransit's own registrations.
internal static class MongoClassMaps
{
    private static readonly GuidSerializer GuidSerializer = new(GuidRepresentation.Standard);

    // Stored as a BSON date (UTC), so it sorts and compares in queries.
    private static readonly DateTimeOffsetSerializer DateTimeOffsetAsDate = new(BsonType.DateTime);

    public static void Register()
    {
        BsonClassMap.TryRegisterClassMap<Entity<Guid>>(cm =>
        {
            cm.MapIdMember(e => e.Id).SetSerializer(GuidSerializer);
        });

        // DomainEvents are never stored.
        BsonClassMap.TryRegisterClassMap<AggregateRoot<Guid>>(_ => { });

        // Enums as strings: a member added or reordered later doesn't change what stored rows mean.
        BsonClassMap.TryRegisterClassMap<UserNotification>(cm =>
        {
            cm.MapMember(n => n.Audience).SetSerializer(new EnumSerializer<NotificationAudience>(BsonType.String));
            cm.MapMember(n => n.RecipientId).SetSerializer(new NullableSerializer<Guid>(GuidSerializer));
            cm.MapMember(n => n.Type).SetSerializer(new EnumSerializer<NotificationType>(BsonType.String));
            cm.MapMember(n => n.SourceId).SetSerializer(GuidSerializer);
            cm.MapMember(n => n.Title);
            cm.MapMember(n => n.Body);
            cm.MapMember(n => n.ActionUrl);
            cm.MapMember(n => n.IsRead);
            cm.MapMember(n => n.CreatedAt).SetSerializer(DateTimeOffsetAsDate);
            cm.MapMember(n => n.ReadAt).SetSerializer(new NullableSerializer<DateTimeOffset>(DateTimeOffsetAsDate));
        });
    }
}
