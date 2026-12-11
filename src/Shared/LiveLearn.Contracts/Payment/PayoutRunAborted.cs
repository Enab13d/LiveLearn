namespace LiveLearn.Contracts.Payment;

// A payout run was aborted because the platform's available Stripe balance didn't cover it (D11); nothing was
// transferred and the earnings roll over to the next run. Period is the month as "2027-01"; Required is the
// run's total, Available the balance it was checked against.
public sealed record PayoutRunAborted(
    Guid PayoutRunId,
    string Period,
    decimal Required,
    decimal Available,
    string Currency,
    DateTimeOffset OccurredOn
);
