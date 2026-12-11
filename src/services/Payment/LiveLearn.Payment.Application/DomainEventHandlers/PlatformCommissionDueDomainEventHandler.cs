using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Messages;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Stages the platform payout in the outbox; it runs only once the amount is saved with the run (D4, D14).
internal sealed class PlatformCommissionDueDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<PlatformCommissionDueDomainEvent>
{
    public async Task Handle(PlatformCommissionDueDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new PayPlatformCommission(notification.PayoutRunId), ct);
    }
}
