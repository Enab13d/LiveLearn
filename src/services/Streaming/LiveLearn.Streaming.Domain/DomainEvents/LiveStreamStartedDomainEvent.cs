using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.DomainEvents;

public sealed record LiveStreamStartedDomainEvent(Guid SessionId, Guid CourseId, Guid HostId, string Title, DateTimeOffset StartedAt) : IDomainEvent;
