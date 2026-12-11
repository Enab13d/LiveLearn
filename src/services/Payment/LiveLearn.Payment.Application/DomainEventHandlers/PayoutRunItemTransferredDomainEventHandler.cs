using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Payment;
using LiveLearn.Payment.Domain.DomainEvents;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Tells the tutor's side (notifications); staged in the outbox and saved with the transferred item (D10).
internal sealed class PayoutRunItemTransferredDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<PayoutRunItemTransferredDomainEvent>
{
    public async Task Handle(PayoutRunItemTransferredDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new TutorTransferCompleted(
            notification.PayoutRunId,
            notification.TutorId,
            notification.Period.ToString(),
            notification.Amount.Amount,
            notification.Amount.Currency,
            notification.TransferredAt), ct);
    }
}
