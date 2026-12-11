using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Domain.DomainEvents;


// Stripe refused the item's transfer for good (D11).
public sealed record PayoutRunItemFailedDomainEvent(Guid PayoutRunId, Guid PayoutRunItemId, Guid TutorId, DateTimeOffset FailedAt) : IDomainEvent;
