using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Settles the item's earnings and posts the Transfer entry, saved with the transferred item (D8, D13).
internal sealed class PayoutRunItemTransferredLedgerDomainEventHandler(IEarningRepository earningRepository, IJournalEntryRepository journalEntryRepository)
    : IDomainEventHandler<PayoutRunItemTransferredDomainEvent>
{
    public async Task Handle(PayoutRunItemTransferredDomainEvent notification, CancellationToken ct)
    {
        // Allocated in the run's own transaction, so an item always has its earnings.
        var earnings = (await earningRepository.FindAsync(e => e.PayoutRunItemId == notification.PayoutRunItemId, ct)).ToList();

        foreach (var earning in earnings)
            earning.MarkTransferred();

        var transferred = earnings.Select(e => new TransferredEarning(e.OrderId, e.OrderLineId, e.Amount)).ToList();

        await journalEntryRepository.AddAsync(
            JournalEntry.ForTransfer(notification.PayoutRunItemId, notification.TutorId, transferred, notification.TransferredAt), ct);
    }
}
