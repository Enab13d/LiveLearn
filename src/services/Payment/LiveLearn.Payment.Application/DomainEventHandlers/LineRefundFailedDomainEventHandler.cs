using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Payment;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Published for every failure, confirmed or not, so Ordering's line never waits for a reply; WasConfirmed
// matters only to the ledger. Staged in the outbox and saved with the failed line (D10).
internal sealed class LineRefundFailedDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<LineRefundFailedDomainEvent>
{
    public async Task Handle(LineRefundFailedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new OrderLineRefundFailed(
            notification.OrderId, notification.OrderLineId, notification.CourseId, notification.StudentId, notification.FailedAt), ct);
    }
}
