namespace LiveLearn.Payment.Domain.Enums;

// D13. Allocated and Transferred come with the payout run (US-PA05).
public enum EarningStatus
{
    // Refund window open; not payable yet.
    Pending,
    // Refund window closed; payable in the next payout run.
    Available,
    // A refund of the line is under way; frozen, so the release skips it.
    RefundInProgress,
    // The line was refunded; final, also after a later refund failure (D6).
    Reversed
}
