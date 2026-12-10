namespace LiveLearn.Payment.Domain.Enums;

// D13.
public enum EarningStatus
{
    // Refund window open; not payable yet.
    Pending,
    // Refund window closed; payable in the next payout run.
    Available,
    // Taken into a payout run item, whose transfer is under way.
    Allocated,
    // Paid to the tutor; final.
    Transferred,
    // A refund of the line is under way; frozen, so the release skips it.
    RefundInProgress,
    // The line was refunded; final, also after a later refund failure (D6).
    Reversed
}
