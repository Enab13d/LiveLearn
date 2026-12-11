using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// The platform's own balance at the PSP (D4, D8, D11). No PSP types cross this port.
public interface IPlatformBalanceGateway
{
    // Available can be transferred or paid out now (payout run, platform payout); Available + Pending is what
    // the ledger's PspClearing is reconciled against, since a sale's money settles for a few days (D8).
    Task<PlatformBalance> GetBalanceAsync(CancellationToken ct);

    // Every movement of the platform balance created at or after `since`, oldest first; reconciliation
    // matches them against the ledger (D8).
    Task<IReadOnlyList<PlatformBalanceTransaction>> ListBalanceTransactionsAsync(DateTimeOffset since, CancellationToken ct);

    // Pays the platform's commission out to LiveLearn's bank once per idempotency key (the PayoutRunId); a retry
    // with the same request returns the same payout. A permanent rejection is a failure; transient errors
    // throw so the caller's retry runs again (D4, D14). An idempotency conflict (a parallel request with the
    // same key still running) is transient too; the key reused with different parameters is a failure, so the
    // caller must send the same request (amount and run) on every retry. PayoutRunId goes into the payout's metadata, so it can be
    // traced back to its run (C1). Returns the payout id.
    Task<Result<string>> CreatePayoutAsync(Money amount, Guid payoutRunId, string idempotencyKey, CancellationToken ct);

    // Re-reads a platform payout for its webhook (D15). A payout that doesn't exist is a failure.
    Task<Result<PlatformPayoutState>> GetPayoutAsync(string payoutId, CancellationToken ct);
}
