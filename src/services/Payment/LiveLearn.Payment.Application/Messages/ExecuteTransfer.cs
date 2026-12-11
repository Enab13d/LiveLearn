namespace LiveLearn.Payment.Application.Messages;

// Payment-internal: creates the Stripe transfer of one payout run item after the run is committed, never
// inside its transaction (D14). PayoutRunId is the run's correlation key (C1).
public sealed record ExecuteTransfer(Guid PayoutRunId, Guid PayoutRunItemId);
