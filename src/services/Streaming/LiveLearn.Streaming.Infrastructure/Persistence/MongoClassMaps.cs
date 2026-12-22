using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using LiveLearn.Streaming.Domain.ValueObjects;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LiveLearn.Streaming.Infrastructure.Persistence;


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

        BsonClassMap.TryRegisterClassMap<Video>(cm =>
        {
            cm.MapMember(v => v.LectureId).SetSerializer(GuidSerializer);
            cm.MapMember(v => v.CourseId).SetSerializer(GuidSerializer);
            cm.MapMember(v => v.Status).SetSerializer(new EnumSerializer<VideoStatus>(BsonType.String));
            cm.MapMember(v => v.RawObjectKey);
            cm.MapMember(v => v.HlsKeyPrefix);
            cm.MapMember(v => v.Duration);
            cm.MapMember(v => v.FileSizeBytes);
        });

        BsonClassMap.TryRegisterClassMap<LiveSession>(cm =>
        {
            cm.MapMember(s => s.CourseId).SetSerializer(GuidSerializer);
            cm.MapMember(s => s.HostId).SetSerializer(GuidSerializer);
            cm.MapMember(s => s.Title);
            cm.MapMember(s => s.Status).SetSerializer(new EnumSerializer<LiveSessionStatus>(BsonType.String));
            cm.MapMember(s => s.StartedAt).SetSerializer(DateTimeOffsetAsDate);
            cm.MapMember(s => s.EndedAt).SetSerializer(new NullableSerializer<DateTimeOffset>(DateTimeOffsetAsDate));
            cm.MapMember(s => s.StreamKeyHash);
            cm.MapField("_chat").SetElementName(nameof(LiveSession.Chat));
        });

        // A positional record: the driver deserializes it through its constructor.
        BsonClassMap.TryRegisterClassMap<ChatMessage>(cm =>
        {
            cm.AutoMap();
            cm.MapMember(m => m.SenderId).SetSerializer(GuidSerializer);
            cm.MapMember(m => m.SentAt).SetSerializer(DateTimeOffsetAsDate);
        });
    }
}
