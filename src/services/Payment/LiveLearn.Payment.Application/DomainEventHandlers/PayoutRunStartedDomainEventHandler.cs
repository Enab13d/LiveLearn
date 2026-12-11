using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Messages;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Stages one transfer per item in the outbox; they run only once the run is saved (D14).
internal sealed class PayoutRunStartedDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<PayoutRunStartedDomainEvent>
{
    public async Task Handle(PayoutRunStartedDomainEvent notification, CancellationToken ct)
    {
        foreach (var itemId in notification.ItemIds)
            await eventBus.PublishAsync(new ExecuteTransfer(notification.PayoutRunId, itemId), ct);
    }
}
