using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.DomainEvents;


public sealed record VideoCreatedDomainEvent(Guid VideoId) : IDomainEvent;
