using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Freezes the earning so the release skips it while the refund is open; saved with the request (D13).
internal sealed class LineRefundRequestedLedgerDomainEventHandler(IEarningRepository earningRepository) : IDomainEventHandler<LineRefundRequestedDomainEvent>
{
    public async Task Handle(LineRefundRequestedDomainEvent notification, CancellationToken ct)
    {
        // Every paid line gets its earning in the paid payment's transaction, so a missing one is a bug.
        var earning = await earningRepository.GetByOrderLineIdAsync(notification.OrderLineId, ct)
            ?? throw new InvalidOperationException($"No earning for order line {notification.OrderLineId}.");

        earning.MarkRefundInProgress();
    }
}
