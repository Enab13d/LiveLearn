using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.DomainEvents;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Ledger side of the sale: one Pending earning per line and the Sale entry, saved with the paid
// payment (D8, D13). MarkPaid raises the event once, and the unique OrderLineId / SourceRef back that up.
internal sealed class OrderPaymentPaidLedgerDomainEventHandler(IEarningRepository earningRepository, IJournalEntryRepository journalEntryRepository) : IDomainEventHandler<OrderPaymentPaidDomainEvent>
{
    public async Task Handle(OrderPaymentPaidDomainEvent notification, CancellationToken ct)
    {
        var shares = new List<SaleLineShares>(notification.Lines.Count);

        foreach (var line in notification.Lines)
        {
            var split = RevenueSplit.For(line.Price, line.TutorShareRate);
            shares.Add(new SaleLineShares(line.OrderLineId, line.TutorId, split.TutorShare, split.PlatformShare));

            var earning = Earning.Create(line.TutorId, notification.OrderId, line.OrderLineId, split.TutorShare, line.TutorShareRate, notification.RefundWindowEndsAt);
            await earningRepository.AddAsync(earning, ct);
        }

        var net = notification.Total - notification.Fee;
        var entry = JournalEntry.ForSale(notification.OrderId, net, notification.Fee, shares, notification.PaidAt);
        await journalEntryRepository.AddAsync(entry, ct);
    }
}
