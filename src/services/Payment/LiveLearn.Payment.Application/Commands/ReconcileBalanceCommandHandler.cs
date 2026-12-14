using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.Commands;


// Books the Stripe balance movements the ledger has no entry for as fee adjustments, then checks PspClearing − platform payouts in
// transit against the Stripe balance (Available + Pending) and alerts on a difference (D8). The ledger records
// a platform payout only on payout.paid, so one Stripe already debited but not yet paid is in transit. A
// mismatch is only logged: a person investigates, nothing is corrected automatically.
internal sealed class ReconcileBalanceCommandHandler(
    IPlatformBalanceGateway platformBalanceGateway,
    IJournalEntryRepository journalEntryRepository,
    ILedgerReader ledgerReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ReconcileBalanceCommandHandler> logger) : ICommandHandler<ReconcileBalanceCommand>
{
    // Covers a few missed daily runs and a payout's time in transit (a couple of business days). Entries are
    // keyed by the Stripe object, so the overlap between runs records nothing twice.
    private static readonly TimeSpan Lookback = TimeSpan.FromDays(7);

    public async Task<Result> Handle(ReconcileBalanceCommand request, CancellationToken ct)
    {
        var transactions = await platformBalanceGateway.ListBalanceTransactionsAsync(timeProvider.GetUtcNow() - Lookback, ct);

        await RecordFeeAdjustmentsAsync(transactions, ct);

        var inTransit = await SumPayoutsInTransitAsync(transactions, ct);

        // Read after the fee adjustments are committed, so they count.
        var pspClearing = await ledgerReader.GetPspClearingAsync(ct);
        var balance = await platformBalanceGateway.GetBalanceAsync(ct);

        var stripeBalance = balance.Available.Amount + balance.Pending.Amount;
        var difference = pspClearing.Amount - inTransit - stripeBalance;

        // Passing differences clear on a later run: a sale, refund or payout recorded between the reads, a refund
        // Stripe has debited but not yet settled (the ledger books it once refunded), a returned payout whose
        // payout.failed isn't processed yet.
        if (difference != 0)
        {
            logger.LogError(
                "ALERT: ledger out of balance with Stripe by {Difference} {Currency}: PspClearing {PspClearing}, payouts in transit {InTransit}, Stripe balance {StripeBalance}",
                difference, pspClearing.Currency, pspClearing.Amount, inTransit, stripeBalance);
        }
        else
        {
            logger.LogInformation(
                "Ledger reconciled with Stripe: PspClearing {PspClearing}, payouts in transit {InTransit}",
                pspClearing.Amount, inTransit);
        }

        return Result.Success();
    }

    // Charges, refunds, transfers and payouts have their own entries; any other movement (Stripe and Connect fees,
    // dispute adjustments, either way) is booked as a fee adjustment, once per balance transaction.
    private async Task RecordFeeAdjustmentsAsync(IReadOnlyList<PlatformBalanceTransaction> transactions, CancellationToken ct)
    {
        var recorded = 0;
        foreach (var transaction in transactions.Where(e => e.Kind == BalanceTransactionKind.Other && e.Amount.Amount != 0))
        {
            var entry = JournalEntry.ForFeeAdjustment(transaction.Id, transaction.Amount, transaction.IsDebit, transaction.CreatedAt);
            if (await journalEntryRepository.ExistsAsync(entry.SourceRef, ct))
                continue;

            await journalEntryRepository.AddAsync(entry, ct);
            recorded++;
        }

        if (recorded == 0)
            return;

        await unitOfWork.CommitAsync(ct);

        logger.LogInformation("Recorded {Count} fee adjustments from Stripe balance transactions", recorded);
    }

    // Platform payouts Stripe debited that neither reached payout.paid in the ledger nor came back as a failure.
    private async Task<decimal> SumPayoutsInTransitAsync(IReadOnlyList<PlatformBalanceTransaction> transactions, CancellationToken ct)
    {
        var returnedPayoutIds = transactions
            .Where(e => e.Kind == BalanceTransactionKind.PayoutFailure)
            .Select(e => e.SourceId)
            .ToHashSet();

        var inTransit = 0m;
        foreach (var payout in transactions.Where(e => e.Kind == BalanceTransactionKind.Payout && e.IsDebit && !returnedPayoutIds.Contains(e.SourceId)))
        {
            // The entry's SourceRef comes from its factory, so the key format lives in one place.
            var paid = JournalEntry.ForPlatformPayout(payout.SourceId!, payout.Amount, payout.CreatedAt);
            if (!await journalEntryRepository.ExistsAsync(paid.SourceRef, ct))
                inTransit += payout.Amount.Amount;
        }

        return inTransit;
    }
}
