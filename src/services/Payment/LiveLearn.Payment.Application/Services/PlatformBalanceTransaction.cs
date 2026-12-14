using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// One movement of the platform balance. Amount is the absolute net amount (what the balance actually moved,
// fees included) and IsDebit gives the direction, so a ledger posting never takes the PSP's sign by mistake.
// SourceId is the PSP object that caused it (charge, refund, transfer or payout id). Reconciliation goes by
// Kind: a Payout is matched by SourceId against platform-payout entries, an Other (debit or credit) by Id
// against fee-adjustment entries; the other kinds are covered by the ledger's own entries (D8).
public sealed record PlatformBalanceTransaction(string Id, BalanceTransactionKind Kind, string? SourceId, Money Amount, bool IsDebit, DateTimeOffset CreatedAt);

public enum BalanceTransactionKind
{
    Charge,
    Refund,
    // A failed refund returned to the balance.
    RefundFailure,
    Transfer,
    Payout,
    // A failed or canceled payout returned to the balance; SourceId is the payout's id, so it leaves the
    // in-transit set.
    PayoutFailure,
    // Anything else the PSP debits or credits (fees, adjustments, disputes); reconciliation's candidates.
    Other
}
