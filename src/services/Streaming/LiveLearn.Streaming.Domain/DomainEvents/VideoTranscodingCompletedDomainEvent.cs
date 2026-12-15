using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.DomainEvents;


public sealed record VideoTranscodingCompletedDomainEvent(Guid VideoId, Guid LectureId, Guid CourseId, TimeSpan Duration, DateTimeOffset CompletedAt) : IDomainEvent;
