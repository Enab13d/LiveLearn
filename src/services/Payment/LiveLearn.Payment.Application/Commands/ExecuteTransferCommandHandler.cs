using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.Commands;


// Pays one tutor's share of a payout run (D11, D14). Only a definite refusal from Stripe fails the item; a
// timeout or transient error throws and the consumer retries with the item still Pending. Two items of one run
// finishing at once conflict on the run's Version, and the loser retries on fresh state (D9).
internal sealed class ExecuteTransferCommandHandler(
    IPayoutRunRepository payoutRunRepository,
    IPayoutAccountRepository payoutAccountRepository,
    ITransferGateway transferGateway,
    IPlatformBalanceGateway platformBalanceGateway,
    ILedgerReader ledgerReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ExecuteTransferCommandHandler> logger) : ICommandHandler<ExecuteTransferCommand>
{
    // Stripe keeps an idempotency key for at least 24 hours; after that a retried create could make a second
    // transfer, so an older item looks for its transfer first (D11).
    private static readonly TimeSpan IdempotencyKeyLifetime = TimeSpan.FromHours(24);

    public async Task<Result> Handle(ExecuteTransferCommand request, CancellationToken ct)
    {
        var run = await payoutRunRepository.GetByItemIdAsync(request.PayoutRunItemId, ct);
        if (run is null)
            return Result.Failure(PayoutRunErrors.ItemNotFound);

        var item = run.Items.First(e => e.Id == request.PayoutRunItemId);

        // Redelivery after the transfer's outcome was committed.
        if (item.Status != PayoutRunItemStatus.Pending)
            return Result.Success();

        var now = timeProvider.GetUtcNow();

        // Items are created with the run, so the run's age is the item's.
        if (now - run.CreatedAt >= IdempotencyKeyLifetime)
        {
            var existingTransferId = await transferGateway.FindTransferByItemIdAsync(item.Id, ct);
            if (existingTransferId is not null)
                return await CommitAsync(run, run.MarkItemTransferred(item.Id, existingTransferId, now), ct);
        }

        // The run took only tutors with a Ready account, and accounts are never deleted, so a missing one is a bug.
        var account = await payoutAccountRepository.GetByTutorIdAsync(item.TutorId, ct)
            ?? throw new InvalidOperationException($"No payout account for tutor {item.TutorId}.");

        // An account that stopped being Ready since the run started is left to Stripe, which refuses the transfer.
        var transferRequest = new TransferRequest(account.StripeAccountId, item.Amount, run.Id, item.Id);

        // Idempotency key = item ID: a retry after a lost response gets the same transfer back (D14).
        var transfer = await transferGateway.CreateTransferAsync(transferRequest, item.Id.ToString(), ct);
        if (transfer.IsSuccess)
            return await CommitAsync(run, run.MarkItemTransferred(item.Id, transfer.Value, now), ct);

        logger.LogError(
            "ALERT: transfer of payout run {PayoutRunId} item {PayoutRunItemId} to tutor {TutorId} rejected by the payment provider: {@Errors}",
            run.Id, item.Id, item.TutorId, transfer.Errors);

        return await CommitAsync(run, run.MarkItemFailed(item.Id, now), ct);
    }

    private async Task<Result> CommitAsync(PayoutRun run, Result result, CancellationToken ct)
    {
        if (!result.IsSuccess)
            return result;

        // The last item settled the run, so the month's commission is due; its amount is fixed in this
        // transaction (D4). The balance is read after this item's transfer, so it no longer counts it.
        if (run.Status == PayoutRunStatus.Completed)
        {
            var freeCash = await ledgerReader.GetPlatformFreeCashAsync(ct);
            var balance = await platformBalanceGateway.GetBalanceAsync(ct);

            var payout = run.SetPlatformPayoutAmount(freeCash, balance.Available);
            if (!payout.IsSuccess)
                return payout;
        }

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
