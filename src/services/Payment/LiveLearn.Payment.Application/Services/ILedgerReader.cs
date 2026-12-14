using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// Balances derived from the committed journal lines (D8).
public interface ILedgerReader
{
    // What the platform may pay out to its bank (D4): PspClearing minus the tutor payables (Pending and
    // Available), RefundPayable and the platform share of lines still inside the refund window. Transfers
    // don't change it, since they lower PspClearing and TutorPayable:Available by the same amount.
    Task<Money> GetPlatformFreeCashAsync(CancellationToken ct);

    // The platform's money held by Stripe as the ledger sees it; reconciled against the Stripe balance (D8).
    Task<Money> GetPspClearingAsync(CancellationToken ct);
}
