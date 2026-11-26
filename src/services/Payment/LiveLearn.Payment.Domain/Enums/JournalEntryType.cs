namespace LiveLearn.Payment.Domain.Enums;

// The business event an entry records (D8). Transfer, PlatformPayout and FeeAdjustment come with
// their first caller (US-PA05).
public enum JournalEntryType
{
    Sale,
    Refund,
    RefundFailed,
    Release
}
