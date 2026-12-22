using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.DomainEvents;

public sealed record LiveStreamEndedDomainEvent(Guid SessionId, Guid CourseId, DateTimeOffset EndedAt) : IDomainEvent;
