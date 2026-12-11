namespace LiveLearn.Payment.Application.Messages;

// Payment-internal: pays the commission of a Completed payout run out to LiveLearn's bank after the run is
// committed, never inside its transaction (D4, D14). PayoutRunId is the run's correlation key (C1).
public sealed record PayPlatformCommission(Guid PayoutRunId);
