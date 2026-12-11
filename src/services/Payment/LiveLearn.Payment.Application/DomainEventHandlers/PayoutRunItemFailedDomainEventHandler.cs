using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Returns the item's earnings to Available, saved with the failed item, so they roll over to the next run (D11).
internal sealed class PayoutRunItemFailedDomainEventHandler(IEarningRepository earningRepository) : IDomainEventHandler<PayoutRunItemFailedDomainEvent>
{
    public async Task Handle(PayoutRunItemFailedDomainEvent notification, CancellationToken ct)
    {
        var earnings = await earningRepository.FindAsync(e => e.PayoutRunItemId == notification.PayoutRunItemId, ct);

        foreach (var earning in earnings)
            earning.ReleaseAllocation();
    }
}
