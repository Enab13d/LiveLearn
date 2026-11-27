using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Ordering;
using LiveLearn.Ordering.Domain.DomainEvents;

namespace LiveLearn.Ordering.Application.DomainEventHandlers;


// Lets Payment accept the student's refund request for the line (D6); staged in the outbox with the line change.
internal sealed class OrderLineEnrolledDomainEventHandler(IEventBus eventBus, TimeProvider timeProvider) : IDomainEventHandler<OrderLineEnrolledDomainEvent>
{
    public async Task Handle(OrderLineEnrolledDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(
            new OrderLineEnrolled(notification.OrderId, notification.OrderLineId, timeProvider.GetUtcNow()), ct);
    }
}
