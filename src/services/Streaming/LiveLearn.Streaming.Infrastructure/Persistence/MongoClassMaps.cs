using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace LiveLearn.Streaming.Infrastructure.Persistence;


// Explicit maps: the aggregate has private setters, a private constructor and its Id on the base class.
// Serializers are set per member, so nothing global clashes with MassTransit's own registrations.
internal static class MongoClassMaps
{
    private static readonly GuidSerializer GuidSerializer = new(GuidRepresentation.Standard);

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
    }
}
