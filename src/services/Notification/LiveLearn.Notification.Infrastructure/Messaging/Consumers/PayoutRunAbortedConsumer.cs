using LiveLearn.Contracts.Payment;
using LiveLearn.Notification.Application.Commands;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Notification.Infrastructure.Messaging.Consumers;


// Tells the admins a payout run was aborted for lack of balance.
internal sealed class PayoutRunAbortedConsumer(ISender mediator, ILogger<PayoutRunAbortedConsumer> logger)
    : IConsumer<PayoutRunAborted>
{
    public async Task Consume(ConsumeContext<PayoutRunAborted> context)
    {
        var msg = context.Message;

        var result = await mediator.Send(
            new NotifyPayoutRunAbortedCommand(msg.PayoutRunId, msg.Period, msg.Required, msg.Available, msg.Currency), context.CancellationToken);
        if (!result.IsSuccess)
        {
            // A business error is acknowledged, not retried.
            logger.LogWarning(
                "Failed to process message {messageName}. Errors: {@errors}",
                nameof(PayoutRunAborted), result.Errors);
        }
    }
}

internal sealed class PayoutRunAbortedConsumerDefinition : ConsumerDefinition<PayoutRunAbortedConsumer>
{
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<PayoutRunAbortedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        // A concurrent duplicate fails on the notification's unique index; the retry finds it and skips.
        endpointConfigurator.UseMessageRetry(cfg => cfg.Interval(3, TimeSpan.FromSeconds(1)));
        endpointConfigurator.UseMongoDbOutbox(context);
    }
}
