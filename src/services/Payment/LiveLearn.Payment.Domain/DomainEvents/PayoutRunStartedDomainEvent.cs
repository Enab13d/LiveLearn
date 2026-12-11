using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Domain.DomainEvents;


// One transfer per item is due (D11).
public sealed record PayoutRunStartedDomainEvent(Guid PayoutRunId, IReadOnlyList<Guid> ItemIds, DateTimeOffset StartedAt) : IDomainEvent;
