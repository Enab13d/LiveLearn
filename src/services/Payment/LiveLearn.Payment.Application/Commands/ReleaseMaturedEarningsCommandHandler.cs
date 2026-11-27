using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Application.Commands;


// One transaction for the whole run: each earning and its Release entry commit together. A rerun finds
// only what is still Pending, and the unique SourceRef release:{earningId} backs that up (D8).
internal sealed class ReleaseMaturedEarningsCommandHandler(
    IEarningRepository earningRepository,
    IJournalEntryRepository journalEntryRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ReleaseMaturedEarningsCommand>
{
    public async Task<Result> Handle(ReleaseMaturedEarningsCommand request, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();

        // RefundInProgress earnings are frozen and skipped until the refund settles (D13).
        var matured = await earningRepository.FindAsync(e => e.Status == EarningStatus.Pending && e.RefundWindowEndsAt <= now, ct);

        foreach (var earning in matured)
        {
            earning.Release(now);

            var entry = JournalEntry.ForRelease(earning.Id, earning.TutorId, earning.OrderId, earning.OrderLineId, earning.Amount, now);
            await journalEntryRepository.AddAsync(entry, ct);
        }

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
