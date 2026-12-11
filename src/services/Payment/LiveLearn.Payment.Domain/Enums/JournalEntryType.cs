namespace LiveLearn.Payment.Domain.Enums;

// The business event an entry records (D8).
public enum JournalEntryType
{
    Sale,
    Refund,
    RefundFailed,
    Release,
    Transfer,
    PlatformPayout,
    PlatformPayoutReturned,
    FeeAdjustment
}
