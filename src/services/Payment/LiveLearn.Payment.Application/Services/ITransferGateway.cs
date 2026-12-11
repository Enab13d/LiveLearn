using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Services;


// Transfers from the platform balance to tutors' connected accounts (D11, D9). No PSP types cross this port.
public interface ITransferGateway
{
    // Creates the transfer once per idempotency key (the payout run item ID); a retry with the same request
    // returns the same transfer. A permanent rejection is a failure; anything else throws. A network error, an
    // idempotency conflict (a parallel request with the same key still running) or a rate limit clears on the
    // caller's retry (D14); a provider-side server error is replayed under the key, so its outcome stays unknown
    // until the key expires and FindTransferByItemIdAsync can tell. The key reused with different parameters is
    // a failure — the item's amount never changes, so a retry sends the same request. Returns the transfer id.
    Task<Result<string>> CreateTransferAsync(TransferRequest request, string idempotencyKey, CancellationToken ct);

    // The transfer made for a payout run item, or null. Used once the idempotency key may have expired (~24 h),
    // when a transfer could exist whose result was never committed (D11).
    Task<string?> FindTransferByItemIdAsync(Guid payoutRunItemId, CancellationToken ct);
}
