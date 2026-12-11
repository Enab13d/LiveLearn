using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Domain.DomainEvents;


// The run is Completed and its platform payout amount is stored (D4).
public sealed record PlatformCommissionDueDomainEvent(Guid PayoutRunId) : IDomainEvent;
