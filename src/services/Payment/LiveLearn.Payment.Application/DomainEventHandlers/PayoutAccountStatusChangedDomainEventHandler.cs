using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Payment;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Staged in the outbox and saved with the new status (D10, D14).
internal sealed class PayoutAccountStatusChangedDomainEventHandler(IEventBus eventBus)
    : IDomainEventHandler<PayoutAccountStatusChangedDomainEvent>
{
    public async Task Handle(PayoutAccountStatusChangedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new TutorPayoutAccountStatusChanged(
            notification.TutorId, notification.Status.ToString(), notification.ChangedAt), ct);
    }
}
