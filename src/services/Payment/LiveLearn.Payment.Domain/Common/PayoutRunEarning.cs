namespace LiveLearn.Payment.Domain.Common;

// An Available earning offered to a payout run.
public sealed record PayoutRunEarning(Guid TutorId, Guid OrderLineId, Money Amount);
