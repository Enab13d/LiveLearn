using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Payment;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Tells Ordering and Enrollment (revokes access); staged in the outbox and saved with the refunded line (D10).
internal sealed class LineRefundedDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<LineRefundedDomainEvent>
{
    public async Task Handle(LineRefundedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new OrderLineRefunded(
            notification.OrderId, notification.OrderLineId, notification.CourseId, notification.StudentId, notification.RefundedAt), ct);
    }
}
