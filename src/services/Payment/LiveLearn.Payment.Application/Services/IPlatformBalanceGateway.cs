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
    // with the same request returns the same payout. A permanent rejection is a failure; anything else throws. A
    // network error, an idempotency conflict (a parallel request with the same key still running) or a rate
    // limit clears on the caller's retry (D14); a provider-side server error is replayed under the key, so its
    // outcome stays unknown until the key expires and FindPayoutByRunIdAsync can tell. The key reused with
    // different parameters is a failure, so the caller must send the same request (amount and run) on every
    // retry. PayoutRunId goes into the payout's metadata, so it can be traced back to its run (C1) and found
    // again. Returns the payout id.
    Task<Result<string>> CreatePayoutAsync(Money amount, Guid payoutRunId, string idempotencyKey, CancellationToken ct);

    // The payout made for a payout run, created at or after `since`, or null. Covers a payout whose result was
    // lost once the idempotency key may have expired (~24 h), so a late redelivery never pays twice (D4).
    Task<string?> FindPayoutByRunIdAsync(Guid payoutRunId, DateTimeOffset since, CancellationToken ct);

    // Re-reads a platform payout for its webhook (D15). A payout that doesn't exist is a failure.
    Task<Result<PlatformPayoutState>> GetPayoutAsync(string payoutId, CancellationToken ct);
}
