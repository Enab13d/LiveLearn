namespace LiveLearn.Contracts.Payment;

// A tutor's payout account changed status (D3): PendingVerification, Ready or Restricted (never NotStarted,
// that is only the default before the first sync). A string, so consumers don't depend on Payment's enum.
// OccurredOn is when Payment synced the account (not Stripe's change time); consumers order by it.
public sealed record TutorPayoutAccountStatusChanged(
    Guid TutorId,
    string Status,
    DateTimeOffset OccurredOn
);
