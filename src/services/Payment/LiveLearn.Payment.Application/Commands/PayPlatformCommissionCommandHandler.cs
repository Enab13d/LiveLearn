using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.Commands;


// Pays the amount stored on the run, so a retry sends the same request under the same key (D4, D14). Nothing
// changes here: the ledger records the payout from the platform's payout.paid (D8).
internal sealed class PayPlatformCommissionCommandHandler(
    IPayoutRunRepository payoutRunRepository,
    IPlatformBalanceGateway platformBalanceGateway,
    ILogger<PayPlatformCommissionCommandHandler> logger) : ICommandHandler<PayPlatformCommissionCommand>
{
    public async Task<Result> Handle(PayPlatformCommissionCommand request, CancellationToken ct)
    {
        var run = await payoutRunRepository.GetByIdAsync(request.PayoutRunId, ct);
        if (run is null)
            return Result.Failure(PayoutRunErrors.NotFound);

        // The message is staged only with the amount, so it is set; no free cash means nothing to pay.
        var amount = run.PlatformPayoutAmount!;
        if (amount.Amount <= 0)
            return Result.Success();

        // Looked up on every delivery, not only after ~24 h like a transfer: the run doesn't record when it was
        // completed, and the lookup is one cheap list call. A payout can't predate its run, but Stripe stamps it
        // with its own clock, so the window opens a day early; the metadata match keeps other payouts out.
        if (await platformBalanceGateway.FindPayoutByRunIdAsync(run.Id, run.CreatedAt - TimeSpan.FromDays(1), ct) is not null)
            return Result.Success();

        // Idempotency key = PayoutRunId: a retry after a lost response gets the same payout back (D4).
        var payout = await platformBalanceGateway.CreatePayoutAsync(amount, run.Id, run.Id.ToString(), ct);
        if (payout.IsSuccess)
            return Result.Success();

        logger.LogError(
            "ALERT: platform payout of payout run {PayoutRunId} ({Amount} {Currency}) rejected by the payment provider: {@Errors}",
            run.Id, amount.Amount, amount.Currency, payout.Errors);

        return Result.Failure(payout.Errors);
    }
}
