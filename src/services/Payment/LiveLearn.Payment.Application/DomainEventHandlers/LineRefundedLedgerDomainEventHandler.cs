using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Reverses the earning and posts the Refund entry, saved with the refunded line (D8, D13). The split is
// recomputed from the line price and the earning's rate, which gives the shares the sale posted (D5).
internal sealed class LineRefundedLedgerDomainEventHandler(IEarningRepository earningRepository, IJournalEntryRepository journalEntryRepository) : IDomainEventHandler<LineRefundedDomainEvent>
{
    public async Task Handle(LineRefundedDomainEvent notification, CancellationToken ct)
    {
        // Every paid line gets its earning in the paid payment's transaction, so a missing one is a bug.
        var earning = await earningRepository.GetByOrderLineIdAsync(notification.OrderLineId, ct)
            ?? throw new InvalidOperationException($"No earning for order line {notification.OrderLineId}.");

        earning.Reverse();

        var split = RevenueSplit.For(notification.LinePrice, earning.TutorShareRate);
        var shares = new SaleLineShares(notification.OrderLineId, earning.TutorId, split.TutorShare, split.PlatformShare);

        await journalEntryRepository.AddAsync(JournalEntry.ForRefund(notification.OrderId, shares, notification.RefundedAt), ct);
    }
}
