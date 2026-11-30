namespace LiveLearn.Payment.Domain.Enums;

// D3. Ready, Restricted and PendingVerification are mapped from the Stripe account by the gateway adapter.
public enum PayoutAccountStatus
{
    // No onboarding submitted yet: the Stripe account may exist, but nothing was synced from it.
    NotStarted,
    // Onboarding under way or under review; transfers not active yet.
    PendingVerification,
    // stripe_transfers is active; the tutor is included in payout runs.
    Ready,
    // Transfers not active and a requirement is past due; the tutor must act.
    Restricted
}
