using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


// The platform's available balance didn't cover the run (D11).
public sealed record PayoutRunAbortedDomainEvent(Guid PayoutRunId, PayoutPeriod Period, Money Required, Money Available, DateTimeOffset AbortedAt) : IDomainEvent;
