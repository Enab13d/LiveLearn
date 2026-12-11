using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Commands;


// The ledger records a platform payout only once it is paid (D4, D8); until then reconciliation counts it as
// in transit. A payout can still fail after it was paid, when the bank returns it; the money is back on the
// Stripe balance, so the recorded payout is reversed. Both entries are keyed by the payout ID, so a redelivered
// webhook records nothing twice, and acting on the re-read status makes the events' order irrelevant.
internal sealed class RecordPlatformPayoutCommandHandler(
    IPlatformBalanceGateway platformBalanceGateway,
    IJournalEntryRepository journalEntryRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RecordPlatformPayoutCommand>
{
    public async Task<Result> Handle(RecordPlatformPayoutCommand request, CancellationToken ct)
    {
        var payout = await platformBalanceGateway.GetPayoutAsync(request.PayoutId, ct);
        if (!payout.IsSuccess)
            return Result.Failure(payout.Errors);

        var paid = JournalEntry.ForPlatformPayout(request.PayoutId, payout.Value.Amount, payout.Value.ArrivedAt);

        JournalEntry entry;
        switch (payout.Value.Status)
        {
            case PlatformPayoutStatus.Paid:
                entry = paid;
                break;

            // Reversed only if it was recorded as paid; one that failed in transit never left the ledger's PspClearing.
            case PlatformPayoutStatus.Failed when await journalEntryRepository.ExistsAsync(paid.SourceRef, ct):
                entry = JournalEntry.ForPlatformPayoutReturned(request.PayoutId, payout.Value.Amount, timeProvider.GetUtcNow());
                break;

            // In transit, or failed before it was paid: nothing to record.
            default:
                return Result.Success();
        }

        // Redelivered webhook: already recorded. The unique SourceRef backs this up against a parallel delivery.
        if (await journalEntryRepository.ExistsAsync(entry.SourceRef, ct))
            return Result.Success();

        await journalEntryRepository.AddAsync(entry, ct);
        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
