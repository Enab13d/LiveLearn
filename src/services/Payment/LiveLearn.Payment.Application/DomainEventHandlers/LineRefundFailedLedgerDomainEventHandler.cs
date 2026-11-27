using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Saved with the failed line (D6, D13). After a confirmed refund the money came back to the platform and
// is owed to the student, while the earning stays Reversed; before it, the money never left, so the
// earning is owed to the tutor again.
internal sealed class LineRefundFailedLedgerDomainEventHandler(IEarningRepository earningRepository, IJournalEntryRepository journalEntryRepository) : IDomainEventHandler<LineRefundFailedDomainEvent>
{
    public async Task Handle(LineRefundFailedDomainEvent notification, CancellationToken ct)
    {
        if (notification.WasConfirmed)
        {
            var entry = JournalEntry.ForRefundFailed(notification.OrderId, notification.OrderLineId, notification.StudentId, notification.LinePrice, notification.FailedAt);
            await journalEntryRepository.AddAsync(entry, ct);
            return;
        }

        // Every paid line gets its earning in the paid payment's transaction, so a missing one is a bug.
        var earning = await earningRepository.GetByOrderLineIdAsync(notification.OrderLineId, ct)
            ?? throw new InvalidOperationException($"No earning for order line {notification.OrderLineId}.");

        earning.CancelRefund();
    }
}
