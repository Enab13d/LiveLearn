using LiveLearn.BuildingBlocks;
using LiveLearn.Contracts.Payment;
using LiveLearn.Payment.Domain.DomainEvents;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.DomainEventHandlers;


// Notifies admins (D10, D11); staged in the outbox and saved with the aborted run.
internal sealed class PayoutRunAbortedDomainEventHandler(IEventBus eventBus, ILogger<PayoutRunAbortedDomainEventHandler> logger)
    : IDomainEventHandler<PayoutRunAbortedDomainEvent>
{
    public async Task Handle(PayoutRunAbortedDomainEvent notification, CancellationToken ct)
    {
        logger.LogError(
            "ALERT: payout run {PayoutRunId} for {Period} aborted: {Required} required, {Available} available",
            notification.PayoutRunId, notification.Period.ToString(), notification.Required.Amount, notification.Available.Amount);

        await eventBus.PublishAsync(new PayoutRunAborted(
            notification.PayoutRunId,
            notification.Period.ToString(),
            notification.Required.Amount,
            notification.Available.Amount,
            notification.Required.Currency,
            notification.AbortedAt), ct);
    }
}
