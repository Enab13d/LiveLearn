using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Domain.DomainEvents;


public sealed record OrderLineEnrolledDomainEvent(Guid OrderId, Guid OrderLineId) : IDomainEvent;
