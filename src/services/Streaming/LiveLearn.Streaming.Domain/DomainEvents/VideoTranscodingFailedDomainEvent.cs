using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.DomainEvents;


public sealed record VideoTranscodingFailedDomainEvent(Guid VideoId, Guid LectureId, Guid CourseId, DateTimeOffset FailedAt) : IDomainEvent;
