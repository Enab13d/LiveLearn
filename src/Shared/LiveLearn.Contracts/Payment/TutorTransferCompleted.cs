namespace LiveLearn.Contracts.Payment;

// A payout run transferred a tutor's released earnings to their Stripe account (D11); one per tutor and run.
// Period is the paid-out month as "2027-01". Stripe then pays the tutor's bank on its own schedule.
public sealed record TutorTransferCompleted(
    Guid PayoutRunId,
    Guid TutorId,
    string Period,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredOn
);
